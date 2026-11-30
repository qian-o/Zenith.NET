using System.Numerics;
using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe class ReflectionPass : DisposableObject
{
    private const int ConstantSlotCount = 4;
    private const uint FlagResetAll = 1 << 0;
    private const uint FlagResetLight = 1 << 1;

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline tracePipeline;
    private readonly ComputePipeline filterPipeline;

    private uint width;
    private uint height;
    private Texture filterScratch = null!;
    private Texture previousHistory = null!;
    private Texture currentHistory = null!;
    private Texture previousHistoryMeta = null!;
    private Texture currentHistoryMeta = null!;
    private Vector2 previousJitterOffset;
    private Vector3 previousCameraPosition;

    public ReflectionPass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)(sizeof(ReflectionConstants) * ConstantSlotCount),
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        string shaderPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Shaders", "Reflection.slang");

        using Shader traceShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "TraceReflectionCS"));
        using Shader filterShader = App.Context.CreateShader(ZenithCompiler.CompileFromFile(App.Context.GraphicsApi, shaderPath, "FilterReflectionCS"));

        tracePipeline = App.Context.CreateComputePipeline(new() { ComputeShader = traceShader });
        filterPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = filterShader });
    }

    public Texture Reflection { get; private set; } = null!;

    public Texture Metadata => previousHistoryMeta;

    public void Record(CommandBuffer commandBuffer, SceneResources scene, GBufferPass gBuffer, GIProbePass giProbe, ShadowPass shadow, in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("Reflection");

        Vector2 effectivePreviousJitter = frame.Reset ? frame.JitterOffset : previousJitterOffset;
        Vector2 invRenderSize = new(1.0f / width, 1.0f / height);
        Vector2 jitterDelta = (frame.JitterOffset - effectivePreviousJitter) * invRenderSize;
        Vector2 previousJitterUv = effectivePreviousJitter * invRenderSize;
        Vector3 effectivePreviousCameraPosition = frame.Reset ? frame.CameraPosition : previousCameraPosition;

        uint resetFlags = (frame.Reset ? FlagResetAll : 0) | (frame.ResetLighting ? FlagResetLight : 0);

        uint strideInBytes = (uint)sizeof(ReflectionConstants);
        ReflectionConstants* slots = stackalloc ReflectionConstants[ConstantSlotCount];

        ReflectionConstants baseConstants = new()
        {
            InverseJitteredViewProjection = frame.InverseJitteredViewProjection,
            PreviousViewProjection = frame.PreviousViewProjection,
            CameraPosition = frame.CameraPosition,
            FrameIndex = frame.FrameIndex,
            PreviousCameraPosition = effectivePreviousCameraPosition,
            Reset = resetFlags,
            Width = width,
            Height = height,
            JitterDelta = jitterDelta,
            PreviousJitterUv = previousJitterUv,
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
            CurrentLinearDepth = shadow.LinearDepth.SampledHandle,
            PreviousLinearDepth = frame.Reset ? default : shadow.PreviousLinearDepth.SampledHandle,
            PreviousHistory = frame.Reset ? default : previousHistory.SampledHandle,
            CurrentHistory = currentHistory.StorageHandle,
            PreviousHistoryMeta = frame.Reset ? default : previousHistoryMeta.SampledHandle,
            CurrentHistoryMeta = currentHistoryMeta.StorageHandle
        };

        slots[0] = baseConstants with { StepSize = 0 };
        slots[1] = baseConstants with
        {
            StepSize = 4,
            FilterInput = currentHistory.SampledHandle,
            FilterOutput = Reflection.StorageHandle,
            PreviousHistoryMeta = currentHistoryMeta.SampledHandle
        };
        slots[2] = baseConstants with
        {
            StepSize = 2,
            FilterInput = Reflection.SampledHandle,
            FilterOutput = filterScratch.StorageHandle,
            PreviousHistoryMeta = currentHistoryMeta.SampledHandle
        };
        slots[3] = baseConstants with
        {
            StepSize = 1,
            FilterInput = filterScratch.SampledHandle,
            FilterOutput = Reflection.StorageHandle,
            PreviousHistoryMeta = currentHistoryMeta.SampledHandle
        };

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)slots,
            SizeInBytes = strideInBytes * ConstantSlotCount
        });

        commandBuffer.Transition(currentHistory, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Transition(currentHistoryMeta, default, TextureLayout.Undefined, TextureLayout.Storage);
        Dispatch(commandBuffer, tracePipeline, 0);

        commandBuffer.Transition(currentHistory, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Transition(currentHistoryMeta, default, TextureLayout.Storage, TextureLayout.Sampled);

        commandBuffer.Transition(Reflection, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        Dispatch(commandBuffer, filterPipeline, strideInBytes);
        commandBuffer.Transition(Reflection, default, TextureLayout.Storage, TextureLayout.Sampled);

        commandBuffer.Transition(filterScratch, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        Dispatch(commandBuffer, filterPipeline, strideInBytes * 2);
        commandBuffer.Transition(filterScratch, default, TextureLayout.Storage, TextureLayout.Sampled);

        commandBuffer.Transition(Reflection, default, TextureLayout.Sampled, TextureLayout.Storage);
        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        Dispatch(commandBuffer, filterPipeline, strideInBytes * 3);
        commandBuffer.Transition(Reflection, default, TextureLayout.Storage, TextureLayout.Sampled);

        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);

        (previousHistory, currentHistory) = (currentHistory, previousHistory);
        (previousHistoryMeta, currentHistoryMeta) = (currentHistoryMeta, previousHistoryMeta);
        previousJitterOffset = frame.JitterOffset;
        previousCameraPosition = frame.CameraPosition;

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

    private void Dispatch(CommandBuffer commandBuffer, ComputePipeline pipeline, uint offsetInBytes)
    {
        ThreadGroup group = pipeline.Desc.ComputeShader.Desc.ThreadGroup;

        commandBuffer.SetPipeline(pipeline);
        commandBuffer.SetConstantBuffer(constantBuffer, offsetInBytes);
        commandBuffer.Dispatch((width + group.X - 1) / group.X, (height + group.Y - 1) / group.Y, 1);
    }

    private void CreateResources(uint targetWidth, uint targetHeight)
    {
        width = targetWidth;
        height = targetHeight;

        Reflection = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        filterScratch = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        previousHistory = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        currentHistory = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        previousHistoryMeta = CreateComputeTexture(PixelFormat.R16G16Float, targetWidth, targetHeight);
        currentHistoryMeta = CreateComputeTexture(PixelFormat.R16G16Float, targetWidth, targetHeight);
    }

    private void DestroyResources()
    {
        currentHistoryMeta?.Dispose();
        currentHistoryMeta = null!;
        previousHistoryMeta?.Dispose();
        previousHistoryMeta = null!;
        currentHistory?.Dispose();
        currentHistory = null!;
        previousHistory?.Dispose();
        previousHistory = null!;
        filterScratch?.Dispose();
        filterScratch = null!;
        Reflection?.Dispose();
        Reflection = null!;

        width = 0;
        height = 0;
        previousJitterOffset = Vector2.Zero;
        previousCameraPosition = Vector3.Zero;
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
    public uint Width;

    [FieldOffset(164)]
    public uint Height;

    [FieldOffset(168)]
    public uint StepSize;

    [FieldOffset(176)]
    public Vector2 JitterDelta;

    [FieldOffset(184)]
    public Vector2 PreviousJitterUv;

    [FieldOffset(192)]
    public SceneEnvironment Environment;

    [FieldOffset(288)]
    public ResourceHandle Scene;

    [FieldOffset(296)]
    public ResourceHandle Vertices;

    [FieldOffset(304)]
    public ResourceHandle Indices;

    [FieldOffset(312)]
    public ResourceHandle Materials;

    [FieldOffset(320)]
    public ResourceHandle Instances;

    [FieldOffset(328)]
    public ResourceHandle AlbedoAndMaterial;

    [FieldOffset(336)]
    public ResourceHandle NormalAndRoughness;

    [FieldOffset(344)]
    public ResourceHandle Depth;

    [FieldOffset(352)]
    public ResourceHandle MotionVectors;

    [FieldOffset(360)]
    public ResourceHandle IrradianceAtlas;

    [FieldOffset(368)]
    public ResourceHandle DistanceAtlas;

    [FieldOffset(376)]
    public ResourceHandle ProbeOffsets;

    [FieldOffset(384)]
    public ResourceHandle LinearSampler;

    [FieldOffset(392)]
    public ResourceHandle CurrentLinearDepth;

    [FieldOffset(400)]
    public ResourceHandle PreviousLinearDepth;

    [FieldOffset(408)]
    public ResourceHandle PreviousHistory;

    [FieldOffset(416)]
    public ResourceHandle CurrentHistory;

    [FieldOffset(424)]
    public ResourceHandle FilterInput;

    [FieldOffset(432)]
    public ResourceHandle FilterOutput;

    [FieldOffset(440)]
    public ResourceHandle PreviousHistoryMeta;

    [FieldOffset(448)]
    public ResourceHandle CurrentHistoryMeta;
}
