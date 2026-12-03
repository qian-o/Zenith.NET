using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe partial class GIProbePass : DisposableObject
{
    private const uint ProbeCount = 2784;
    private const uint SteadyStateStride = 4;
    private const uint IrradianceAtlasWidth = 512;
    private const uint IrradianceAtlasHeight = 352;
    private const uint DistanceAtlasWidth = 1024;
    private const uint DistanceAtlasHeight = 704;
    private const uint ProbeOffsetAtlasWidth = 64;
    private const uint ProbeOffsetAtlasHeight = 44;
    private const float SteadyStateHysteresis = 0.96f;

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline pipeline;

    private Texture previousIrradianceAtlas;
    private Texture currentIrradianceAtlas;
    private Texture previousDistanceAtlas;
    private Texture currentDistanceAtlas;
    private Texture previousProbeOffsets;
    private Texture currentProbeOffsets;
    private uint remainingWarmupFrameCount;

    public GIProbePass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)sizeof(GIProbeConstants),
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        using Shader shader = App.Context.CreateShader(UpdateProbesCS(App.Context.GraphicsApi));
        pipeline = App.Context.CreateComputePipeline(new() { ComputeShader = shader });

        LinearSampler = App.Context.CreateSampler(SamplerDesc.LinearClamp());

        previousIrradianceAtlas = CreateAtlasTexture(PixelFormat.R16G16B16A16Float, IrradianceAtlasWidth, IrradianceAtlasHeight);
        currentIrradianceAtlas = CreateAtlasTexture(PixelFormat.R16G16B16A16Float, IrradianceAtlasWidth, IrradianceAtlasHeight);
        previousDistanceAtlas = CreateAtlasTexture(PixelFormat.R16G16Float, DistanceAtlasWidth, DistanceAtlasHeight);
        currentDistanceAtlas = CreateAtlasTexture(PixelFormat.R16G16Float, DistanceAtlasWidth, DistanceAtlasHeight);
        previousProbeOffsets = CreateAtlasTexture(PixelFormat.R16G16B16A16Float, ProbeOffsetAtlasWidth, ProbeOffsetAtlasHeight);
        currentProbeOffsets = CreateAtlasTexture(PixelFormat.R16G16B16A16Float, ProbeOffsetAtlasWidth, ProbeOffsetAtlasHeight);
    }

    public Texture IrradianceAtlas => currentIrradianceAtlas;

    public Texture DistanceAtlas => currentDistanceAtlas;

    public Texture ProbeOffsets => currentProbeOffsets;

    public Sampler LinearSampler { get; }

    public void Record(CommandBuffer commandBuffer, SceneResources scene, SkyPass sky, in FrameContext frame)
    {
        commandBuffer.BeginDebugEvent("GI Probe");

        if (!frame.Reset)
        {
            (previousIrradianceAtlas, currentIrradianceAtlas) = (currentIrradianceAtlas, previousIrradianceAtlas);
            (previousDistanceAtlas, currentDistanceAtlas) = (currentDistanceAtlas, previousDistanceAtlas);
            (previousProbeOffsets, currentProbeOffsets) = (currentProbeOffsets, previousProbeOffsets);
        }

        if (frame.ResetLighting)
        {
            remainingWarmupFrameCount = 13;
        }

        float distanceHysteresis = frame.FrameIndex switch
        {
            0 => 0.0f,
            1 or 2 or 3 => 0.75f,
            _ => SteadyStateHysteresis
        };

        float irradianceHysteresis;
        uint probeStride = SteadyStateStride;
        uint probePhase = frame.FrameIndex & (SteadyStateStride - 1);

        if (remainingWarmupFrameCount > 0)
        {
            remainingWarmupFrameCount--;

            if (remainingWarmupFrameCount >= 12)
            {
                irradianceHysteresis = 0.0f;
                probeStride = 1;
                probePhase = 0;
            }
            else if (remainingWarmupFrameCount >= 9)
            {
                irradianceHysteresis = 0.75f;
                probeStride = 1;
                probePhase = 0;
            }
            else
            {
                irradianceHysteresis = 0.90f;
            }
        }
        else
        {
            irradianceHysteresis = SteadyStateHysteresis;
        }

        GIProbeConstants constants = new()
        {
            FrameIndex = frame.FrameIndex,
            IrradianceHysteresis = irradianceHysteresis,
            DistanceHysteresis = distanceHysteresis,
            ProbeStride = probeStride,
            ProbePhase = probePhase,
            Environment = frame.Environment,
            Scene = scene.AccelerationStructure,
            Vertices = scene.Vertices,
            Indices = scene.Indices,
            Materials = scene.Materials,
            Instances = scene.Instances,
            PreviousIrradianceAtlas = irradianceHysteresis > 0.0f ? previousIrradianceAtlas.SampledHandle : default,
            PreviousDistanceAtlas = distanceHysteresis > 0.0f ? previousDistanceAtlas.SampledHandle : default,
            PreviousProbeOffsets = distanceHysteresis > 0.0f ? previousProbeOffsets.SampledHandle : default,
            CurrentIrradianceAtlas = currentIrradianceAtlas.StorageHandle,
            CurrentDistanceAtlas = currentDistanceAtlas.StorageHandle,
            CurrentProbeOffsets = currentProbeOffsets.StorageHandle,
            LinearSampler = LinearSampler.Handle,
            SkyLut = sky.SkyLut.SampledHandle,
            SkySampler = sky.SkySampler.Handle
        };

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)(&constants),
            SizeInBytes = (uint)sizeof(GIProbeConstants)
        });

        if (probeStride is 1)
        {
            commandBuffer.Transition(currentIrradianceAtlas, default, TextureLayout.Undefined, TextureLayout.Storage);
            commandBuffer.Transition(currentDistanceAtlas, default, TextureLayout.Undefined, TextureLayout.Storage);
            commandBuffer.Transition(currentProbeOffsets, default, TextureLayout.Undefined, TextureLayout.Storage);

            commandBuffer.SetPipeline(pipeline);
            commandBuffer.SetConstantBuffer(constantBuffer, 0);
            commandBuffer.Dispatch(ProbeCount, 1, 1);

            commandBuffer.Transition(currentIrradianceAtlas, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Transition(currentDistanceAtlas, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Transition(currentProbeOffsets, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        }
        else
        {
            commandBuffer.Transition(previousIrradianceAtlas, default, TextureLayout.Sampled, TextureLayout.CopySrc);
            commandBuffer.Transition(currentIrradianceAtlas, default, TextureLayout.Undefined, TextureLayout.CopyDst);
            commandBuffer.Transition(previousDistanceAtlas, default, TextureLayout.Sampled, TextureLayout.CopySrc);
            commandBuffer.Transition(currentDistanceAtlas, default, TextureLayout.Undefined, TextureLayout.CopyDst);
            commandBuffer.Transition(previousProbeOffsets, default, TextureLayout.Sampled, TextureLayout.CopySrc);
            commandBuffer.Transition(currentProbeOffsets, default, TextureLayout.Undefined, TextureLayout.CopyDst);

            commandBuffer.CopyTexture(previousIrradianceAtlas, default, default, currentIrradianceAtlas, default, default, new()
            {
                Width = IrradianceAtlasWidth,
                Height = IrradianceAtlasHeight,
                Depth = 1
            });
            commandBuffer.CopyTexture(previousDistanceAtlas, default, default, currentDistanceAtlas, default, default, new()
            {
                Width = DistanceAtlasWidth,
                Height = DistanceAtlasHeight,
                Depth = 1
            });
            commandBuffer.CopyTexture(previousProbeOffsets, default, default, currentProbeOffsets, default, default, new()
            {
                Width = ProbeOffsetAtlasWidth,
                Height = ProbeOffsetAtlasHeight,
                Depth = 1
            });

            commandBuffer.Transition(previousIrradianceAtlas, default, TextureLayout.CopySrc, TextureLayout.Sampled);
            commandBuffer.Transition(currentIrradianceAtlas, default, TextureLayout.CopyDst, TextureLayout.Storage);
            commandBuffer.Transition(previousDistanceAtlas, default, TextureLayout.CopySrc, TextureLayout.Sampled);
            commandBuffer.Transition(currentDistanceAtlas, default, TextureLayout.CopyDst, TextureLayout.Storage);
            commandBuffer.Transition(previousProbeOffsets, default, TextureLayout.CopySrc, TextureLayout.Sampled);
            commandBuffer.Transition(currentProbeOffsets, default, TextureLayout.CopyDst, TextureLayout.Storage);
            commandBuffer.Barrier(BarrierStages.Copy, BarrierStages.ComputeShading);

            commandBuffer.SetPipeline(pipeline);
            commandBuffer.SetConstantBuffer(constantBuffer, 0);
            commandBuffer.Dispatch(ProbeCount / SteadyStateStride, 1, 1);

            commandBuffer.Transition(currentIrradianceAtlas, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Transition(currentDistanceAtlas, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Transition(currentProbeOffsets, default, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        }

        commandBuffer.EndDebugEvent();
    }

    protected override void Destroy()
    {
        currentProbeOffsets?.Dispose();
        previousProbeOffsets?.Dispose();
        currentDistanceAtlas?.Dispose();
        previousDistanceAtlas?.Dispose();
        currentIrradianceAtlas?.Dispose();
        previousIrradianceAtlas?.Dispose();
        LinearSampler?.Dispose();
        pipeline?.Dispose();
        constantBuffer?.Dispose();
    }

    private static Texture CreateAtlasTexture(PixelFormat format, uint width, uint height)
    {
        return App.Context.CreateTexture(TextureDesc.Texture2D(format, width, height, 1, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.TransferSrc | TextureUsages.TransferDst
        });
    }
}

[StructLayout(LayoutKind.Explicit, Size = 256)]
file struct GIProbeConstants
{
    [FieldOffset(0)]
    public uint FrameIndex;

    [FieldOffset(4)]
    public float IrradianceHysteresis;

    [FieldOffset(8)]
    public float DistanceHysteresis;

    [FieldOffset(12)]
    public uint ProbeStride;

    [FieldOffset(16)]
    public uint ProbePhase;

    [FieldOffset(32)]
    public SceneEnvironment Environment;

    [FieldOffset(128)]
    public ResourceHandle Scene;

    [FieldOffset(136)]
    public ResourceHandle Vertices;

    [FieldOffset(144)]
    public ResourceHandle Indices;

    [FieldOffset(152)]
    public ResourceHandle Materials;

    [FieldOffset(160)]
    public ResourceHandle Instances;

    [FieldOffset(168)]
    public ResourceHandle PreviousIrradianceAtlas;

    [FieldOffset(176)]
    public ResourceHandle PreviousDistanceAtlas;

    [FieldOffset(184)]
    public ResourceHandle PreviousProbeOffsets;

    [FieldOffset(192)]
    public ResourceHandle CurrentIrradianceAtlas;

    [FieldOffset(200)]
    public ResourceHandle CurrentDistanceAtlas;

    [FieldOffset(208)]
    public ResourceHandle CurrentProbeOffsets;

    [FieldOffset(216)]
    public ResourceHandle LinearSampler;

    [FieldOffset(224)]
    public ResourceHandle SkyLut;

    [FieldOffset(232)]
    public ResourceHandle SkySampler;
}
