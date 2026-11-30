using System.Numerics;
using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Zenith.NET.Extensions.Upscaling;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe class OutputPass : DisposableObject
{
    private const int BloomLevelCount = 5;
    private const int ConstantSlotCount = (BloomLevelCount * 2) + 1;
    private const uint FlagFirstMip = 1 << 0;
    private const uint FlagOutputLuminance = 1 << 1;
    private const uint FlagUseHistory = 1 << 2;

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline bloomDownsamplePipeline;
    private readonly ComputePipeline bloomUpsamplePipeline;
    private readonly GraphicsPipeline toneMappingPipeline;
    private readonly GraphicsPipeline toneMappingLuminancePipeline;
    private readonly GraphicsPipeline antialiasingPipeline;
    private readonly Sampler linearSampler;
    private readonly Texture[] downsampleMips = new Texture[BloomLevelCount];
    private readonly Texture[] upsampleMips = new Texture[BloomLevelCount - 1];

    private uint width;
    private uint height;
    private Texture? toneMappedColor;
    private Texture bloomHistory = null!;

    public OutputPass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)(sizeof(OutputConstants) * ConstantSlotCount),
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        string shaderPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Shaders", "Output.slang");

        using Shader downsampleShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "BloomDownsampleCS"));
        using Shader upsampleShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "BloomUpsampleCS"));
        using Shader vertexShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "FullscreenVS"));
        using Shader toneMappingFragmentShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "ToneMappingFS"));
        using Shader antialiasingFragmentShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "AntialiasingFS"));

        bloomDownsamplePipeline = App.Context.CreateComputePipeline(new() { ComputeShader = downsampleShader });
        bloomUpsamplePipeline = App.Context.CreateComputePipeline(new() { ComputeShader = upsampleShader });
        toneMappingPipeline = CreateFullscreenPipeline(vertexShader, toneMappingFragmentShader, App.ColorFormat);
        toneMappingLuminancePipeline = CreateFullscreenPipeline(vertexShader, toneMappingFragmentShader, PixelFormat.R16G16B16A16Float);
        antialiasingPipeline = CreateFullscreenPipeline(vertexShader, antialiasingFragmentShader, App.ColorFormat);

        linearSampler = App.Context.CreateSampler(SamplerDesc.LinearClamp());
    }

    public Texture Color { get; private set; } = null!;

    public void Record(CommandBuffer commandBuffer, GBufferPass gBuffer, Texture input, in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("Output");

        uint strideInBytes = (uint)sizeof(OutputConstants);
        OutputConstants* slots = stackalloc OutputConstants[ConstantSlotCount];

        float inverseExposure = 1.0f / MathF.Max(frame.Environment.Exposure, 0.1f);
        float threshold = 1.30f * inverseExposure;
        float knee = 0.45f * inverseExposure;
        bool useBloomHistory = !frame.ResetLighting;
        uint firstMipFlags = FlagFirstMip | (useBloomHistory ? FlagUseHistory : 0);

        Texture src = input;
        for (int i = 0; i < BloomLevelCount; i++)
        {
            bool useHistory = i is 0 && useBloomHistory;
            Texture dst = downsampleMips[i];
            slots[i] = new()
            {
                Width = dst.Desc.Width,
                Height = dst.Desc.Height,
                FrameIndex = frame.FrameIndex,
                Flags = i is 0 ? firstMipFlags : 0,
                TexelSize = new(1.0f / src.Desc.Width, 1.0f / src.Desc.Height),
                ParameterA = threshold,
                ParameterB = knee,
                PrimaryTexture = src.SampledHandle,
                SecondaryTexture = useHistory ? bloomHistory.SampledHandle : default,
                MotionVectors = useHistory ? gBuffer.MotionVectors.SampledHandle : default,
                Destination = dst.StorageHandle,
                LinearSampler = linearSampler.Handle
            };
            src = dst;
        }

        Texture upsampleSrc = downsampleMips[BloomLevelCount - 1];
        for (int i = BloomLevelCount - 2; i >= 0; i--)
        {
            Texture detail = downsampleMips[i];
            Texture dst = upsampleMips[i];
            int slotIndex = (BloomLevelCount * 2) - 2 - i;
            slots[slotIndex] = new()
            {
                Width = dst.Desc.Width,
                Height = dst.Desc.Height,
                FrameIndex = frame.FrameIndex,
                Flags = 0,
                TexelSize = new(1.0f / upsampleSrc.Desc.Width, 1.0f / upsampleSrc.Desc.Height),
                ParameterA = 1.20f,
                ParameterB = 0.0f,
                PrimaryTexture = upsampleSrc.SampledHandle,
                SecondaryTexture = detail.SampledHandle,
                MotionVectors = default,
                Destination = dst.StorageHandle,
                LinearSampler = linearSampler.Handle
            };
            upsampleSrc = dst;
        }

        const int ToneMappingSlot = (BloomLevelCount * 2) - 1;

        Texture toneMappingTarget = toneMappedColor ?? Color;
        slots[ToneMappingSlot] = new()
        {
            Width = toneMappingTarget.Desc.Width,
            Height = toneMappingTarget.Desc.Height,
            FrameIndex = frame.FrameIndex,
            Flags = toneMappedColor is not null ? FlagOutputLuminance : 0,
            TexelSize = Vector2.Zero,
            ParameterA = frame.Environment.Exposure,
            ParameterB = 0.065f,
            PrimaryTexture = input.SampledHandle,
            SecondaryTexture = upsampleMips[0].SampledHandle,
            MotionVectors = default,
            Destination = default,
            LinearSampler = linearSampler.Handle
        };

        uint activeSlotCount = ConstantSlotCount - 1;

        if (toneMappedColor is not null)
        {
            slots[ConstantSlotCount - 1] = new()
            {
                Width = Color.Desc.Width,
                Height = Color.Desc.Height,
                FrameIndex = frame.FrameIndex,
                Flags = 0,
                TexelSize = new(1.0f / toneMappedColor.Desc.Width, 1.0f / toneMappedColor.Desc.Height),
                ParameterA = 0.0f,
                ParameterB = 0.0f,
                PrimaryTexture = toneMappedColor.SampledHandle,
                SecondaryTexture = default,
                MotionVectors = default,
                Destination = default,
                LinearSampler = linearSampler.Handle
            };
            activeSlotCount = ConstantSlotCount;
        }

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)slots,
            SizeInBytes = strideInBytes * activeSlotCount
        });

        ThreadGroup downsampleGroup = bloomDownsamplePipeline.Desc.ComputeShader.Desc.ThreadGroup;
        commandBuffer.SetPipeline(bloomDownsamplePipeline);

        for (uint i = 0; i < BloomLevelCount; i++)
        {
            Texture dst = downsampleMips[i];
            commandBuffer.Transition(dst, default, TextureLayout.Undefined, TextureLayout.Storage);
            commandBuffer.SetConstantBuffer(constantBuffer, i * strideInBytes);
            commandBuffer.Dispatch((dst.Desc.Width + downsampleGroup.X - 1) / downsampleGroup.X, (dst.Desc.Height + downsampleGroup.Y - 1) / downsampleGroup.Y, 1);
            commandBuffer.Transition(dst, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        }

        ThreadGroup upsampleGroup = bloomUpsamplePipeline.Desc.ComputeShader.Desc.ThreadGroup;
        commandBuffer.SetPipeline(bloomUpsamplePipeline);

        for (int i = BloomLevelCount - 2; i >= 0; i--)
        {
            Texture dst = upsampleMips[i];
            uint slotIndex = (uint)((BloomLevelCount * 2) - 2 - i);
            commandBuffer.Transition(dst, default, TextureLayout.Undefined, TextureLayout.Storage);
            commandBuffer.SetConstantBuffer(constantBuffer, slotIndex * strideInBytes);
            commandBuffer.Dispatch((dst.Desc.Width + upsampleGroup.X - 1) / upsampleGroup.X, (dst.Desc.Height + upsampleGroup.Y - 1) / upsampleGroup.Y, 1);
            commandBuffer.Transition(dst, default, TextureLayout.Storage, TextureLayout.Sampled);

            if (i > 0)
            {
                commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
            }
            else
            {
                commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.FragmentShading);
            }
        }

        DrawFullscreen(commandBuffer, toneMappedColor is not null ? toneMappingLuminancePipeline : toneMappingPipeline, toneMappingTarget, ToneMappingSlot * strideInBytes);

        if (toneMappedColor is not null)
        {
            DrawFullscreen(commandBuffer, antialiasingPipeline, Color, (ConstantSlotCount - 1) * strideInBytes);
        }

        (bloomHistory, downsampleMips[0]) = (downsampleMips[0], bloomHistory);

        commandBuffer.EndDebugEvent();
    }

    public void Resize(uint targetWidth, uint targetHeight, bool hasAntialiasing)
    {
        if (width == targetWidth && height == targetHeight && (toneMappedColor is not null) == hasAntialiasing)
        {
            return;
        }

        DestroyResources();
        CreateResources(targetWidth, targetHeight, hasAntialiasing);
    }

    protected override void Destroy()
    {
        DestroyResources();

        linearSampler?.Dispose();
        antialiasingPipeline?.Dispose();
        toneMappingLuminancePipeline?.Dispose();
        toneMappingPipeline?.Dispose();
        bloomUpsamplePipeline?.Dispose();
        bloomDownsamplePipeline?.Dispose();
        constantBuffer?.Dispose();
    }

    private void CreateResources(uint targetWidth, uint targetHeight, bool hasAntialiasing)
    {
        width = targetWidth;
        height = targetHeight;

        TextureDesc colorDesc = TextureDesc.ColorAttachment(App.ColorFormat, targetWidth, targetHeight, 1, SampleCount.Count1);

        Color = App.Context.CreateTexture(colorDesc with
        {
            Usages = colorDesc.Usages | TextureUsages.UpscalingInput
        });

        if (hasAntialiasing)
        {
            toneMappedColor = App.Context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight, 1, SampleCount.Count1));
        }

        uint mipWidth = targetWidth;
        uint mipHeight = targetHeight;
        for (int i = 0; i < BloomLevelCount; i++)
        {
            mipWidth = Math.Max(1, mipWidth / 2);
            mipHeight = Math.Max(1, mipHeight / 2);

            downsampleMips[i] = CreateBloomTexture(mipWidth, mipHeight);

            if (i < BloomLevelCount - 1)
            {
                upsampleMips[i] = CreateBloomTexture(mipWidth, mipHeight);
            }
        }

        bloomHistory = CreateBloomTexture(downsampleMips[0].Desc.Width, downsampleMips[0].Desc.Height);
    }

    private void DestroyResources()
    {
        bloomHistory?.Dispose();
        bloomHistory = null!;

        for (int i = upsampleMips.Length - 1; i >= 0; i--)
        {
            upsampleMips[i]?.Dispose();
            upsampleMips[i] = null!;
        }

        for (int i = downsampleMips.Length - 1; i >= 0; i--)
        {
            downsampleMips[i]?.Dispose();
            downsampleMips[i] = null!;
        }

        toneMappedColor?.Dispose();
        toneMappedColor = null;
        Color?.Dispose();
        Color = null!;

        width = 0;
        height = 0;
    }

    private void DrawFullscreen(CommandBuffer commandBuffer, GraphicsPipeline pipeline, Texture target, uint offsetInBytes)
    {
        commandBuffer.Transition(target, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.DontCare(target)], null);
        commandBuffer.SetPipeline(pipeline);
        commandBuffer.SetConstantBuffer(constantBuffer, offsetInBytes);
        commandBuffer.Draw(3, 1, 0, 0);
        commandBuffer.EndRenderPass();
        commandBuffer.Transition(target, default, TextureLayout.ColorAttachment, TextureLayout.Sampled);
    }

    private static GraphicsPipeline CreateFullscreenPipeline(Shader vertexShader, Shader fragmentShader, PixelFormat colorFormat)
    {
        return App.Context.CreateGraphicsPipeline(new()
        {
            VertexShader = vertexShader,
            FragmentShader = fragmentShader,
            InputLayouts = [],
            PrimitiveTopology = PrimitiveTopology.TriangleList,
            AttachmentFormats = new()
            {
                ColorFormats = [colorFormat],
                SampleCount = SampleCount.Count1
            },
            RenderState = new()
            {
                Rasterizer = RasterizerState.CullNone(),
                DepthStencil = DepthStencilState.DepthNone(),
                Blend = BlendState.Opaque()
            }
        });
    }

    private static Texture CreateBloomTexture(uint width, uint height)
    {
        return App.Context.CreateTexture(TextureDesc.Texture2D(PixelFormat.R16G16B16A16Float, width, height, 1, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage
        });
    }
}

[StructLayout(LayoutKind.Explicit, Size = 256)]
file struct OutputConstants
{
    [FieldOffset(0)]
    public uint Width;

    [FieldOffset(4)]
    public uint Height;

    [FieldOffset(8)]
    public uint FrameIndex;

    [FieldOffset(12)]
    public uint Flags;

    [FieldOffset(16)]
    public Vector2 TexelSize;

    [FieldOffset(24)]
    public float ParameterA;

    [FieldOffset(28)]
    public float ParameterB;

    [FieldOffset(32)]
    public ResourceHandle PrimaryTexture;

    [FieldOffset(40)]
    public ResourceHandle SecondaryTexture;

    [FieldOffset(48)]
    public ResourceHandle MotionVectors;

    [FieldOffset(56)]
    public ResourceHandle Destination;

    [FieldOffset(64)]
    public ResourceHandle LinearSampler;
}
