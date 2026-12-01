using System.Numerics;
using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Zenith.NET.Extensions.Upscaling;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe class LightingPass : DisposableObject
{
    public const PixelFormat ColorFormat = PixelFormat.R16G16B16A16Float;

    private const uint FlagReset = 1 << 0;
    private const uint FlagHasReactiveMask = 1 << 1;

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline pipeline;

    private uint width;
    private uint height;

    public LightingPass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)sizeof(LightingConstants),
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        using Shader shader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, Path.Combine(AppContext.BaseDirectory, "Assets", "Shaders", "Lighting.slang"), "LightingCS"));
        pipeline = App.Context.CreateComputePipeline(new() { ComputeShader = shader });
    }

    public Texture Color { get; private set; } = null!;

    public Texture? ReactiveMask { get; private set; }

    public void Record(CommandBuffer commandBuffer,
                       SceneResources scene,
                       GBufferPass gBuffer,
                       GIProbePass giProbe,
                       ShadowPass shadow,
                       ReflectionPass reflection,
                       in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("Lighting");

        uint flags = (frame.ResetLighting ? FlagReset : 0) | (ReactiveMask is not null ? FlagHasReactiveMask : 0);

        LightingConstants constants = new()
        {
            InverseJitteredViewProjection = frame.InverseJitteredViewProjection,
            CameraPosition = frame.CameraPosition,
            Flags = flags,
            RenderSize = new(width, height),
            PixelFootprintScale = frame.PixelFootprintScale,
            Environment = frame.Environment,
            Scene = scene.AccelerationStructure,
            Vertices = scene.Vertices,
            Indices = scene.Indices,
            Materials = scene.Materials,
            Instances = scene.Instances,
            AlbedoAndMaterial = gBuffer.AlbedoAndMaterial.SampledHandle,
            NormalAndRoughness = gBuffer.NormalAndRoughness.SampledHandle,
            Depth = gBuffer.Depth.SampledHandle,
            MotionVectors = gBuffer.MotionVectors.SampledHandle,
            ShadowAO = shadow.ShadowAO.SampledHandle,
            IrradianceAtlas = giProbe.IrradianceAtlas.SampledHandle,
            DistanceAtlas = giProbe.DistanceAtlas.SampledHandle,
            LinearSampler = giProbe.LinearSampler.Handle,
            PreviousLinearDepth = frame.ResetLighting ? default : shadow.PreviousLinearDepth.SampledHandle,
            Color = Color.StorageHandle,
            ReactiveMask = ReactiveMask?.StorageHandle ?? default,
            ProbeOffsets = giProbe.ProbeOffsets.SampledHandle,
            ShadowHistoryLength = shadow.HistoryLength.SampledHandle,
            Reflection = reflection.Reflection.SampledHandle,
            ReflectionMetadata = reflection.Metadata.SampledHandle
        };

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)(&constants),
            SizeInBytes = (uint)sizeof(LightingConstants)
        });

        commandBuffer.Transition(Color, default, TextureLayout.Undefined, TextureLayout.Storage);

        if (ReactiveMask is not null)
        {
            commandBuffer.Transition(ReactiveMask, default, TextureLayout.Undefined, TextureLayout.Storage);
        }

        ThreadGroup group = pipeline.Desc.ComputeShader.Desc.ThreadGroup;

        commandBuffer.SetPipeline(pipeline);
        commandBuffer.SetConstantBuffer(constantBuffer, 0);
        commandBuffer.Dispatch((width + group.X - 1) / group.X, (height + group.Y - 1) / group.Y, 1);

        commandBuffer.Transition(Color, default, TextureLayout.Storage, TextureLayout.Sampled);

        if (ReactiveMask is not null)
        {
            commandBuffer.Transition(ReactiveMask, default, TextureLayout.Storage, TextureLayout.Sampled);
        }

        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);

        commandBuffer.EndDebugEvent();
    }

    public void Resize(uint targetWidth, uint targetHeight, bool hasReactiveMask)
    {
        if (width == targetWidth && height == targetHeight && (ReactiveMask is not null) == hasReactiveMask)
        {
            return;
        }

        DestroyResources();
        CreateResources(targetWidth, targetHeight, hasReactiveMask);
    }

    protected override void Destroy()
    {
        DestroyResources();

        pipeline?.Dispose();
        constantBuffer?.Dispose();
    }

    private void CreateResources(uint targetWidth, uint targetHeight, bool hasReactiveMask)
    {
        width = targetWidth;
        height = targetHeight;

        Color = CreateUpscalingTexture(ColorFormat, targetWidth, targetHeight);

        if (hasReactiveMask)
        {
            ReactiveMask = CreateUpscalingTexture(PixelFormat.R16Float, targetWidth, targetHeight);
        }
    }

    private void DestroyResources()
    {
        ReactiveMask?.Dispose();
        ReactiveMask = null;
        Color?.Dispose();
        Color = null!;

        width = 0;
        height = 0;
    }

    private static Texture CreateUpscalingTexture(PixelFormat format, uint width, uint height)
    {
        return App.Context.CreateTexture(TextureDesc.Texture2D(format, width, height, 1, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.UpscalingInput
        });
    }
}

[StructLayout(LayoutKind.Explicit, Size = 512)]
file struct LightingConstants
{
    [FieldOffset(0)]
    public Matrix4x4 InverseJitteredViewProjection;

    [FieldOffset(64)]
    public Vector3 CameraPosition;

    [FieldOffset(76)]
    public uint Flags;

    [FieldOffset(80)]
    public Vector2 RenderSize;

    [FieldOffset(88)]
    public float PixelFootprintScale;

    [FieldOffset(96)]
    public SceneEnvironment Environment;

    [FieldOffset(192)]
    public ResourceHandle Scene;

    [FieldOffset(200)]
    public ResourceHandle Vertices;

    [FieldOffset(208)]
    public ResourceHandle Indices;

    [FieldOffset(216)]
    public ResourceHandle Materials;

    [FieldOffset(224)]
    public ResourceHandle Instances;

    [FieldOffset(232)]
    public ResourceHandle AlbedoAndMaterial;

    [FieldOffset(240)]
    public ResourceHandle NormalAndRoughness;

    [FieldOffset(248)]
    public ResourceHandle Depth;

    [FieldOffset(256)]
    public ResourceHandle MotionVectors;

    [FieldOffset(264)]
    public ResourceHandle ShadowAO;

    [FieldOffset(272)]
    public ResourceHandle IrradianceAtlas;

    [FieldOffset(280)]
    public ResourceHandle DistanceAtlas;

    [FieldOffset(288)]
    public ResourceHandle LinearSampler;

    [FieldOffset(296)]
    public ResourceHandle PreviousLinearDepth;

    [FieldOffset(304)]
    public ResourceHandle Color;

    [FieldOffset(312)]
    public ResourceHandle ReactiveMask;

    [FieldOffset(320)]
    public ResourceHandle ProbeOffsets;

    [FieldOffset(328)]
    public ResourceHandle ShadowHistoryLength;

    [FieldOffset(336)]
    public ResourceHandle Reflection;

    [FieldOffset(344)]
    public ResourceHandle ReflectionMetadata;
}
