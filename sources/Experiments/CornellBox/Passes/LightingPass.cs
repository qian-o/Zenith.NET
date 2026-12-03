using System.Numerics;
using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Zenith.NET.Extensions.Upscaling;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe partial class LightingPass : DisposableObject
{
    public const PixelFormat ColorFormat = PixelFormat.R16G16B16A16Float;

    private const uint FlagReset = 1u << 0;
    private const uint FlagHasReactiveMask = 1u << 1;

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline lightingPipeline;
    private readonly ComputePipeline glassPipeline;
    private readonly ComputePipeline skyPipeline;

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

        using Shader lightingShader = App.Context.CreateShader(LightingCS(App.Context.GraphicsApi));
        using Shader glassShader = App.Context.CreateShader(GlassCS(App.Context.GraphicsApi));
        using Shader skyShader = App.Context.CreateShader(SkyCS(App.Context.GraphicsApi));

        lightingPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = lightingShader });
        glassPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = glassShader });
        skyPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = skyShader });
    }

    public Texture Color { get; private set; } = null!;

    public Texture? ReactiveMask { get; private set; }

    public void Record(CommandBuffer commandBuffer,
                       SceneResources scene,
                       GBufferPass gBuffer,
                       SkyPass sky,
                       GIProbePass giProbe,
                       ShadowPass shadow,
                       ReflectionPass reflection,
                       in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("Lighting");

        uint flags = (frame.ResetLighting ? FlagReset : 0u) | (ReactiveMask is not null ? FlagHasReactiveMask : 0u);

        LightingConstants constants = new()
        {
            InverseJitteredViewProjection = frame.InverseJitteredViewProjection,
            CameraPosition = frame.CameraPosition,
            Flags = flags,
            RenderSize = new(width, height),
            PixelFootprintScale = frame.PixelFootprintScale,
            CameraRayTopLeft = frame.CameraRayTopLeft,
            CameraRayStepX = frame.CameraRayStepX,
            CameraRayStepY = frame.CameraRayStepY,
            CameraForward = frame.CameraForward,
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
            PreviousLinearDepth = frame.ResetLighting ? default : shadow.PreviousLinearDepth.SampledHandle,
            ShadowAO = shadow.ShadowAO.SampledHandle,
            ShadowHistoryLength = shadow.HistoryLength.SampledHandle,
            Reflection = reflection.Reflection.SampledHandle,
            ReflectionMetadata = reflection.Metadata.SampledHandle,
            IrradianceAtlas = giProbe.IrradianceAtlas.SampledHandle,
            DistanceAtlas = giProbe.DistanceAtlas.SampledHandle,
            ProbeOffsets = giProbe.ProbeOffsets.SampledHandle,
            LinearSampler = giProbe.LinearSampler.Handle,
            SkyLut = sky.SkyLut.SampledHandle,
            SkySampler = sky.SkySampler.Handle,
            Color = Color.StorageHandle,
            ReactiveMask = ReactiveMask?.StorageHandle ?? default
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

        Dispatch(commandBuffer, lightingPipeline);
        Dispatch(commandBuffer, glassPipeline);
        Dispatch(commandBuffer, skyPipeline);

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

        skyPipeline?.Dispose();
        glassPipeline?.Dispose();
        lightingPipeline?.Dispose();
        constantBuffer?.Dispose();
    }

    private void Dispatch(CommandBuffer commandBuffer, ComputePipeline pipeline)
    {
        ThreadGroup group = pipeline.Desc.ComputeShader.Desc.ThreadGroup;

        commandBuffer.SetPipeline(pipeline);
        commandBuffer.SetConstantBuffer(constantBuffer, 0);
        commandBuffer.Dispatch((width + group.X - 1) / group.X, (height + group.Y - 1) / group.Y, 1);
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
    public Vector3 CameraRayTopLeft;

    [FieldOffset(112)]
    public Vector3 CameraRayStepX;

    [FieldOffset(128)]
    public Vector3 CameraRayStepY;

    [FieldOffset(144)]
    public Vector3 CameraForward;

    [FieldOffset(160)]
    public SceneEnvironment Environment;

    [FieldOffset(256)]
    public ResourceHandle Scene;

    [FieldOffset(264)]
    public ResourceHandle Vertices;

    [FieldOffset(272)]
    public ResourceHandle Indices;

    [FieldOffset(280)]
    public ResourceHandle Materials;

    [FieldOffset(288)]
    public ResourceHandle Instances;

    [FieldOffset(296)]
    public ResourceHandle AlbedoAndMaterial;

    [FieldOffset(304)]
    public ResourceHandle NormalAndRoughness;

    [FieldOffset(312)]
    public ResourceHandle Depth;

    [FieldOffset(320)]
    public ResourceHandle MotionVectors;

    [FieldOffset(328)]
    public ResourceHandle PreviousLinearDepth;

    [FieldOffset(336)]
    public ResourceHandle ShadowAO;

    [FieldOffset(344)]
    public ResourceHandle ShadowHistoryLength;

    [FieldOffset(352)]
    public ResourceHandle Reflection;

    [FieldOffset(360)]
    public ResourceHandle ReflectionMetadata;

    [FieldOffset(368)]
    public ResourceHandle IrradianceAtlas;

    [FieldOffset(376)]
    public ResourceHandle DistanceAtlas;

    [FieldOffset(384)]
    public ResourceHandle ProbeOffsets;

    [FieldOffset(392)]
    public ResourceHandle LinearSampler;

    [FieldOffset(400)]
    public ResourceHandle SkyLut;

    [FieldOffset(408)]
    public ResourceHandle SkySampler;

    [FieldOffset(416)]
    public ResourceHandle Color;

    [FieldOffset(424)]
    public ResourceHandle ReactiveMask;
}
