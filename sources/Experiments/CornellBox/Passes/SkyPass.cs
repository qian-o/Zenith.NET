using System.Runtime.InteropServices;
using CornellBox.Models;
using Zenith.NET;
using Buffer = Zenith.NET.Buffer;

namespace CornellBox.Passes;

internal unsafe partial class SkyPass : DisposableObject
{
    private const uint MipCount = 6;
    private const uint LutWidth = 1024;
    private const uint LutHeight = 512;

    private static readonly float[] PrefilterConeAngles = [0.024f, 0.068f, 0.16f, 0.34f, 0.62f];

    private readonly Buffer constantBuffer;
    private readonly ComputePipeline bakeMip0Pipeline;
    private readonly ComputePipeline prefilterMipPipeline;
    private readonly TextureView[] mipViews = new TextureView[MipCount];

    private float lastElapsedSeconds = float.NaN;

    public SkyPass()
    {
        constantBuffer = App.Context.CreateBuffer(new()
        {
            SizeInBytes = (uint)sizeof(SkyConstants) * MipCount,
            Usages = BufferUsages.Constant,
            Residency = MemoryResidency.CpuWriteOnly
        });

        using Shader bakeMip0Shader = App.Context.CreateShader(BakeSkyMip0CS(App.Context.GraphicsApi));
        using Shader prefilterMipShader = App.Context.CreateShader(PrefilterSkyMipCS(App.Context.GraphicsApi));

        bakeMip0Pipeline = App.Context.CreateComputePipeline(new() { ComputeShader = bakeMip0Shader });
        prefilterMipPipeline = App.Context.CreateComputePipeline(new() { ComputeShader = prefilterMipShader });

        SkySampler = App.Context.CreateSampler(SamplerDesc.LinearClamp() with { AddressU = AddressMode.Wrap });
        SkyLut = App.Context.CreateTexture(TextureDesc.Texture2D(PixelFormat.R16G16B16A16Float, LutWidth, LutHeight, MipCount, SampleCount.Count1) with
        {
            Usages = TextureUsages.Sampled | TextureUsages.Storage
        });

        for (uint mip = 0; mip < MipCount; mip++)
        {
            mipViews[mip] = App.Context.CreateTextureView(TextureViewDesc.Texture2D(SkyLut, PixelFormat.R16G16B16A16Float, mip, 1));
        }
    }

    public Texture SkyLut { get; }

    public Sampler SkySampler { get; }

    public void Record(CommandBuffer commandBuffer, in FrameContext frame)
    {
        if (!frame.ResetLighting && frame.Environment.ElapsedSeconds == lastElapsedSeconds)
        {
            return;
        }

        commandBuffer.BeginDebugEvent("Sky LUT");

        uint strideInBytes = (uint)sizeof(SkyConstants);
        SkyConstants* slots = stackalloc SkyConstants[(int)MipCount];

        for (uint mip = 0; mip < MipCount; mip++)
        {
            uint mipWidth = Math.Max(1u, LutWidth >> (int)mip);
            uint mipHeight = Math.Max(1u, LutHeight >> (int)mip);

            slots[mip] = new()
            {
                Width = mipWidth,
                Height = mipHeight,
                ConeAngle = mip is 0 ? 0.0f : PrefilterConeAngles[(int)(mip - 1)],
                Environment = frame.Environment,
                SourceMip = mip is 0 ? default : mipViews[mip - 1].SampledHandle,
                Destination = mipViews[mip].StorageHandle,
                LinearSampler = SkySampler.Handle
            };
        }

        constantBuffer.Upload(0, new()
        {
            Pointer = (nint)slots,
            SizeInBytes = strideInBytes * MipCount
        });

        for (uint mip = 0; mip < MipCount; mip++)
        {
            uint mipWidth = slots[mip].Width;
            uint mipHeight = slots[mip].Height;
            TextureSubresource subresource = new() { MipLevel = mip };
            ComputePipeline pipeline = mip is 0 ? bakeMip0Pipeline : prefilterMipPipeline;
            ThreadGroup group = pipeline.Desc.ComputeShader.Desc.ThreadGroup;

            commandBuffer.Transition(SkyLut, subresource, TextureLayout.Undefined, TextureLayout.Storage);
            commandBuffer.SetPipeline(pipeline);
            commandBuffer.SetConstantBuffer(constantBuffer, mip * strideInBytes);
            commandBuffer.Dispatch((mipWidth + group.X - 1) / group.X, (mipHeight + group.Y - 1) / group.Y, 1);
            commandBuffer.Transition(SkyLut, subresource, TextureLayout.Storage, TextureLayout.Sampled);
            commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);
        }

        lastElapsedSeconds = frame.Environment.ElapsedSeconds;

        commandBuffer.EndDebugEvent();
    }

    protected override void Destroy()
    {
        for (int i = mipViews.Length - 1; i >= 0; i--)
        {
            mipViews[i]?.Dispose();
        }

        SkyLut?.Dispose();
        SkySampler?.Dispose();
        prefilterMipPipeline?.Dispose();
        bakeMip0Pipeline?.Dispose();
        constantBuffer?.Dispose();
    }
}

[StructLayout(LayoutKind.Explicit, Size = 256)]
file struct SkyConstants
{
    [FieldOffset(0)]
    public uint Width;

    [FieldOffset(4)]
    public uint Height;

    [FieldOffset(8)]
    public float ConeAngle;

    [FieldOffset(16)]
    public SceneEnvironment Environment;

    [FieldOffset(112)]
    public ResourceHandle SourceMip;

    [FieldOffset(120)]
    public ResourceHandle Destination;

    [FieldOffset(128)]
    public ResourceHandle LinearSampler;
}
