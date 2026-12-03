using System.Numerics;
using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe partial class ReflectionPass : DisposableObject
{
    private const uint FlagResetAll = 1u << 0;
    private const uint FlagResetLight = 1u << 1;

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline tracePipeline;
    private readonly ComputePipeline filterPipeline;

    private uint width;
    private uint height;
    private Texture previousHistory = null!;
    private Texture currentHistory = null!;
    private Texture previousHistoryMetadata = null!;
    private Texture currentHistoryMetadata = null!;

    public ReflectionPass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)sizeof(ReflectionConstants),
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        using Shader traceShader = App.Context.CreateShader(TraceReflectionCS(App.Context.GraphicsApi));
        using Shader filterShader = App.Context.CreateShader(FilterReflectionCS(App.Context.GraphicsApi));

        tracePipeline = App.Context.CreateComputePipeline(new() { ComputeShader = traceShader });
        filterPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = filterShader });
    }

    public Texture Reflection { get; private set; } = null!;

    public Texture Metadata => currentHistoryMetadata;

    public void Record(CommandBuffer commandBuffer,
                       SceneResources scene,
                       GBufferPass gBuffer,
                       SkyPass sky,
                       GIProbePass giProbe,
                       ShadowPass shadow,
                       in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("Reflection");

        if (!frame.Reset)
        {
            (previousHistory, currentHistory) = (currentHistory, previousHistory);
            (previousHistoryMetadata, currentHistoryMetadata) = (currentHistoryMetadata, previousHistoryMetadata);
        }

        uint resetFlags = (frame.Reset ? FlagResetAll : 0u) | (frame.ResetLighting ? FlagResetLight : 0u);

        ReflectionConstants constants = new()
        {
            InverseJitteredViewProjection = frame.InverseJitteredViewProjection,
            PreviousViewProjection = frame.PreviousViewProjection,
            CameraPosition = frame.CameraPosition,
            FrameIndex = frame.FrameIndex,
            PreviousCameraPosition = frame.PreviousCameraPosition,
            Reset = resetFlags,
            CameraRayTopLeft = frame.CameraRayTopLeft,
            Width = width,
            CameraRayStepX = frame.CameraRayStepX,
            Height = height,
            CameraRayStepY = frame.CameraRayStepY,
            JitterDelta = frame.JitterDelta,
            PreviousJitterUV = frame.PreviousJitterUV,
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
            IrradianceAtlas = giProbe.IrradianceAtlas.SampledHandle,
            DistanceAtlas = giProbe.DistanceAtlas.SampledHandle,
            ProbeOffsets = giProbe.ProbeOffsets.SampledHandle,
            LinearSampler = giProbe.LinearSampler.Handle,
            SkyLut = sky.SkyLut.SampledHandle,
            SkySampler = sky.SkySampler.Handle,
            CurrentLinearDepth = shadow.LinearDepth.SampledHandle,
            PreviousLinearDepth = frame.Reset ? default : shadow.PreviousLinearDepth.SampledHandle,
            PreviousHistory = frame.Reset ? default : previousHistory.SampledHandle,
            CurrentHistory = currentHistory.StorageHandle,
            PreviousHistoryMetadata = frame.Reset ? default : previousHistoryMetadata.SampledHandle,
            CurrentHistoryMetadata = currentHistoryMetadata.StorageHandle,
            FilterInput = currentHistory.SampledHandle,
            FilterMetadata = currentHistoryMetadata.SampledHandle,
            FilterOutput = Reflection.StorageHandle
        };

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)(&constants),
            SizeInBytes = (uint)sizeof(ReflectionConstants)
        });

        commandBuffer.Transition(currentHistory, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Transition(currentHistoryMetadata, default, TextureLayout.Undefined, TextureLayout.Storage);
        Dispatch(commandBuffer, tracePipeline);

        commandBuffer.Transition(currentHistory, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Transition(currentHistoryMetadata, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Transition(Reflection, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);

        Dispatch(commandBuffer, filterPipeline);

        commandBuffer.Transition(Reflection, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);

        commandBuffer.EndDebugEvent();
    }

    public void Resize(uint targetWidth, uint targetHeight)
    {
        if (width == targetWidth && height == targetHeight)
        {
            return;
        }

        DestroyResources();
        CreateResources(targetWidth, targetHeight);
    }

    protected override void Destroy()
    {
        DestroyResources();

        filterPipeline?.Dispose();
        tracePipeline?.Dispose();
        constantBuffer?.Dispose();
    }

    private void Dispatch(CommandBuffer commandBuffer, ComputePipeline pipeline)
    {
        ThreadGroup group = pipeline.Desc.ComputeShader.Desc.ThreadGroup;

        commandBuffer.SetPipeline(pipeline);
        commandBuffer.SetConstantBuffer(constantBuffer, 0);
        commandBuffer.Dispatch((width + group.X - 1) / group.X, (height + group.Y - 1) / group.Y, 1);
    }

    private void CreateResources(uint targetWidth, uint targetHeight)
    {
        width = targetWidth;
        height = targetHeight;

        Reflection = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        previousHistory = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        currentHistory = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        previousHistoryMetadata = CreateComputeTexture(PixelFormat.R16G16Float, targetWidth, targetHeight);
        currentHistoryMetadata = CreateComputeTexture(PixelFormat.R16G16Float, targetWidth, targetHeight);
    }

    private void DestroyResources()
    {
        currentHistoryMetadata?.Dispose();
        currentHistoryMetadata = null!;
        previousHistoryMetadata?.Dispose();
        previousHistoryMetadata = null!;
        currentHistory?.Dispose();
        currentHistory = null!;
        previousHistory?.Dispose();
        previousHistory = null!;
        Reflection?.Dispose();
        Reflection = null!;

        width = 0;
        height = 0;
    }

    private static Texture CreateComputeTexture(PixelFormat format, uint width, uint height)
    {
        return App.Context.CreateTexture(TextureDesc.Texture2D(format, width, height, 1, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage
        });
    }
}

[StructLayout(LayoutKind.Explicit, Size = 512)]
file struct ReflectionConstants
{
    [FieldOffset(0)]
    public Matrix4x4 InverseJitteredViewProjection;

    [FieldOffset(64)]
    public Matrix4x4 PreviousViewProjection;

    [FieldOffset(128)]
    public Vector3 CameraPosition;

    [FieldOffset(140)]
    public uint FrameIndex;

    [FieldOffset(144)]
    public Vector3 PreviousCameraPosition;

    [FieldOffset(156)]
    public uint Reset;

    [FieldOffset(160)]
    public Vector3 CameraRayTopLeft;

    [FieldOffset(172)]
    public uint Width;

    [FieldOffset(176)]
    public Vector3 CameraRayStepX;

    [FieldOffset(188)]
    public uint Height;

    [FieldOffset(192)]
    public Vector3 CameraRayStepY;

    [FieldOffset(208)]
    public Vector2 JitterDelta;

    [FieldOffset(216)]
    public Vector2 PreviousJitterUV;

    [FieldOffset(224)]
    public SceneEnvironment Environment;

    [FieldOffset(320)]
    public ResourceHandle Scene;

    [FieldOffset(328)]
    public ResourceHandle Vertices;

    [FieldOffset(336)]
    public ResourceHandle Indices;

    [FieldOffset(344)]
    public ResourceHandle Materials;

    [FieldOffset(352)]
    public ResourceHandle Instances;

    [FieldOffset(360)]
    public ResourceHandle AlbedoAndMaterial;

    [FieldOffset(368)]
    public ResourceHandle NormalAndRoughness;

    [FieldOffset(376)]
    public ResourceHandle Depth;

    [FieldOffset(384)]
    public ResourceHandle MotionVectors;

    [FieldOffset(392)]
    public ResourceHandle IrradianceAtlas;

    [FieldOffset(400)]
    public ResourceHandle DistanceAtlas;

    [FieldOffset(408)]
    public ResourceHandle ProbeOffsets;

    [FieldOffset(416)]
    public ResourceHandle LinearSampler;

    [FieldOffset(424)]
    public ResourceHandle SkyLut;

    [FieldOffset(432)]
    public ResourceHandle SkySampler;

    [FieldOffset(440)]
    public ResourceHandle CurrentLinearDepth;

    [FieldOffset(448)]
    public ResourceHandle PreviousLinearDepth;

    [FieldOffset(456)]
    public ResourceHandle PreviousHistory;

    [FieldOffset(464)]
    public ResourceHandle CurrentHistory;

    [FieldOffset(472)]
    public ResourceHandle PreviousHistoryMetadata;

    [FieldOffset(480)]
    public ResourceHandle CurrentHistoryMetadata;

    [FieldOffset(488)]
    public ResourceHandle FilterInput;

    [FieldOffset(496)]
    public ResourceHandle FilterMetadata;

    [FieldOffset(504)]
    public ResourceHandle FilterOutput;
}
