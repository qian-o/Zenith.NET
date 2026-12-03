using System.Numerics;
using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe partial class ShadowPass : DisposableObject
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
    private Texture previousHistoryLength = null!;
    private Texture currentHistoryLength = null!;
    private Texture previousLinearDepth = null!;
    private Texture currentLinearDepth = null!;

    public ShadowPass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)sizeof(ShadowConstants),
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        using Shader traceShader = App.Context.CreateShader(TraceShadowCS(App.Context.GraphicsApi));
        using Shader filterShader = App.Context.CreateShader(FilterShadowCS(App.Context.GraphicsApi));

        tracePipeline = App.Context.CreateComputePipeline(new() { ComputeShader = traceShader });
        filterPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = filterShader });
    }

    public Texture ShadowAO { get; private set; } = null!;

    public Texture LinearDepth => currentLinearDepth;

    public Texture PreviousLinearDepth => previousLinearDepth;

    public Texture HistoryLength => currentHistoryLength;

    public void Record(CommandBuffer commandBuffer, SceneResources scene, GBufferPass gBuffer, in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("Shadow");

        if (!frame.Reset)
        {
            (previousHistory, currentHistory) = (currentHistory, previousHistory);
            (previousHistoryLength, currentHistoryLength) = (currentHistoryLength, previousHistoryLength);
            (previousLinearDepth, currentLinearDepth) = (currentLinearDepth, previousLinearDepth);
        }

        uint resetFlags = (frame.Reset ? FlagResetAll : 0u) | (frame.ResetLighting ? FlagResetLight : 0u);

        ShadowConstants constants = new()
        {
            InverseJitteredViewProjection = frame.InverseJitteredViewProjection,
            CameraPosition = frame.CameraPosition,
            FrameIndex = frame.FrameIndex,
            PreviousCameraPosition = frame.PreviousCameraPosition,
            CameraRayTopLeft = frame.CameraRayTopLeft,
            NightLightIntensity = frame.Environment.NightLightIntensity,
            CameraRayStepX = frame.CameraRayStepX,
            SoftKeyCosRadius = frame.Environment.SoftKeyCosRadius,
            CameraRayStepY = frame.CameraRayStepY,
            Reset = resetFlags,
            Width = width,
            Height = height,
            JitterDelta = frame.JitterDelta,
            KeyLightDirection = frame.Environment.KeyLightDirection,
            Scene = scene.AccelerationStructure,
            AlbedoAndMaterial = gBuffer.AlbedoAndMaterial.SampledHandle,
            NormalAndRoughness = gBuffer.NormalAndRoughness.SampledHandle,
            Depth = gBuffer.Depth.SampledHandle,
            MotionVectors = gBuffer.MotionVectors.SampledHandle,
            PreviousLinearDepth = frame.Reset ? default : previousLinearDepth.SampledHandle,
            CurrentLinearDepth = currentLinearDepth.StorageHandle,
            PreviousHistory = frame.Reset ? default : previousHistory.SampledHandle,
            CurrentHistory = currentHistory.StorageHandle,
            PreviousHistoryLength = frame.Reset ? default : previousHistoryLength.SampledHandle,
            CurrentHistoryLength = currentHistoryLength.StorageHandle,
            FilterInput = currentHistory.SampledHandle,
            FilterLinearDepth = currentLinearDepth.SampledHandle,
            FilterHistoryLength = currentHistoryLength.SampledHandle,
            FilterOutput = ShadowAO.StorageHandle
        };

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)(&constants),
            SizeInBytes = (uint)sizeof(ShadowConstants)
        });

        commandBuffer.Transition(currentLinearDepth, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Transition(currentHistory, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Transition(currentHistoryLength, default, TextureLayout.Undefined, TextureLayout.Storage);
        Dispatch(commandBuffer, tracePipeline);

        commandBuffer.Transition(currentLinearDepth, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Transition(currentHistory, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Transition(currentHistoryLength, default, TextureLayout.Storage, TextureLayout.Sampled);
        commandBuffer.Transition(ShadowAO, default, TextureLayout.Undefined, TextureLayout.Storage);
        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);

        Dispatch(commandBuffer, filterPipeline);

        commandBuffer.Transition(ShadowAO, default, TextureLayout.Storage, TextureLayout.Sampled);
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

        ShadowAO = CreateComputeTexture(PixelFormat.R8G8B8A8UNorm, targetWidth, targetHeight);
        previousHistory = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        currentHistory = CreateComputeTexture(PixelFormat.R16G16B16A16Float, targetWidth, targetHeight);
        previousHistoryLength = CreateComputeTexture(PixelFormat.R16G16Float, targetWidth, targetHeight);
        currentHistoryLength = CreateComputeTexture(PixelFormat.R16G16Float, targetWidth, targetHeight);
        previousLinearDepth = CreateComputeTexture(PixelFormat.R32Float, targetWidth, targetHeight);
        currentLinearDepth = CreateComputeTexture(PixelFormat.R32Float, targetWidth, targetHeight);
    }

    private void DestroyResources()
    {
        currentLinearDepth?.Dispose();
        currentLinearDepth = null!;
        previousLinearDepth?.Dispose();
        previousLinearDepth = null!;
        currentHistoryLength?.Dispose();
        currentHistoryLength = null!;
        previousHistoryLength?.Dispose();
        previousHistoryLength = null!;
        currentHistory?.Dispose();
        currentHistory = null!;
        previousHistory?.Dispose();
        previousHistory = null!;
        ShadowAO?.Dispose();
        ShadowAO = null!;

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
file struct ShadowConstants
{
    [FieldOffset(0)]
    public Matrix4x4 InverseJitteredViewProjection;

    [FieldOffset(64)]
    public Vector3 CameraPosition;

    [FieldOffset(76)]
    public uint FrameIndex;

    [FieldOffset(80)]
    public Vector3 PreviousCameraPosition;

    [FieldOffset(96)]
    public Vector3 CameraRayTopLeft;

    [FieldOffset(108)]
    public float NightLightIntensity;

    [FieldOffset(112)]
    public Vector3 CameraRayStepX;

    [FieldOffset(124)]
    public float SoftKeyCosRadius;

    [FieldOffset(128)]
    public Vector3 CameraRayStepY;

    [FieldOffset(140)]
    public uint Reset;

    [FieldOffset(144)]
    public uint Width;

    [FieldOffset(148)]
    public uint Height;

    [FieldOffset(152)]
    public Vector2 JitterDelta;

    [FieldOffset(160)]
    public Vector3 KeyLightDirection;

    [FieldOffset(176)]
    public ResourceHandle Scene;

    [FieldOffset(184)]
    public ResourceHandle AlbedoAndMaterial;

    [FieldOffset(192)]
    public ResourceHandle NormalAndRoughness;

    [FieldOffset(200)]
    public ResourceHandle Depth;

    [FieldOffset(208)]
    public ResourceHandle MotionVectors;

    [FieldOffset(216)]
    public ResourceHandle PreviousLinearDepth;

    [FieldOffset(224)]
    public ResourceHandle CurrentLinearDepth;

    [FieldOffset(232)]
    public ResourceHandle PreviousHistory;

    [FieldOffset(240)]
    public ResourceHandle CurrentHistory;

    [FieldOffset(248)]
    public ResourceHandle PreviousHistoryLength;

    [FieldOffset(256)]
    public ResourceHandle CurrentHistoryLength;

    [FieldOffset(264)]
    public ResourceHandle FilterInput;

    [FieldOffset(272)]
    public ResourceHandle FilterLinearDepth;

    [FieldOffset(280)]
    public ResourceHandle FilterHistoryLength;

    [FieldOffset(288)]
    public ResourceHandle FilterOutput;
}
