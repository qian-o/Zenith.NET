using System.Runtime.InteropServices;

namespace Zenith.NET.Views;

internal unsafe partial class ViewBridge : DisposableObject
{
    private readonly Sampler sampler;
    private readonly Buffer constants;
    private readonly ComputePipeline computePipeline;
    private readonly GraphicsPipeline graphicsPipeline;
    private readonly HashSet<ViewPresenter> presenters = [];

    public ViewBridge(GraphicsContext context)
    {
        Context = context;

        sampler = context.CreateSampler(SamplerDesc.LinearClamp());
        constants = context.CreateBuffer(BufferDesc.Constant((uint)sizeof(Constants)));

        using Shader computeShader = context.CreateShader(BlitBufferCS(context.GraphicsApi));
        computePipeline = context.CreateComputePipeline(new() { ComputeShader = computeShader });

        using Shader vertexShader = context.CreateShader(BlitTextureVS(context.GraphicsApi));
        using Shader fragmentShader = context.CreateShader(BlitTextureFS(context.GraphicsApi));
        graphicsPipeline = context.CreateGraphicsPipeline(new()
        {
            VertexShader = vertexShader,
            FragmentShader = fragmentShader,
            InputLayouts = [],
            PrimitiveTopology = PrimitiveTopology.TriangleList,
            AttachmentFormats = new()
            {
                ColorFormats = [ViewHelper.SurfaceFormat],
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

    public GraphicsContext Context { get; }

    public void Register(ViewPresenter presenter)
    {
        presenters.Add(presenter);
    }

    public void Unregister(ViewPresenter presenter)
    {
        presenters.Remove(presenter);
    }

    public void Blit(Texture src, TextureLayout srcLayout, Texture dst, TextureLayout dstLayout, ReadOnlySpan<Submission> waits)
    {
        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        Constants data = new()
        {
            Source = src.SampledHandle,
            Sampler = sampler.Handle
        };

        commandBuffer.Upload(constants, 0, new()
        {
            Pointer = (nint)(&data),
            SizeInBytes = (uint)sizeof(Constants)
        });
        commandBuffer.Barrier(BarrierStages.Copy, BarrierStages.FragmentShading);

        if (srcLayout is not TextureLayout.Sampled)
        {
            commandBuffer.Transition(src, default, srcLayout, TextureLayout.Sampled);
        }

        commandBuffer.Transition(dst, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);

        commandBuffer.BeginRenderPass([ColorAttachment.DontCare(dst)], null);
        commandBuffer.SetPipeline(graphicsPipeline);
        commandBuffer.SetConstantBuffer(constants, 0);
        commandBuffer.Draw(3, 1, 0, 0);
        commandBuffer.EndRenderPass();

        commandBuffer.Transition(dst, default, TextureLayout.ColorAttachment, dstLayout);

        if (srcLayout is not TextureLayout.Sampled)
        {
            commandBuffer.Transition(src, default, TextureLayout.Sampled, srcLayout);
        }

        commandBuffer.Submit(waits).Wait();
    }

    public void Blit(Texture src,
                     TextureLayout srcLayout,
                     Buffer gpuBuffer,
                     Buffer cpuBuffer,
                     uint width,
                     uint height,
                     ReadOnlySpan<Submission> waits)
    {
        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        Constants data = new()
        {
            Width = width,
            Height = height,
            Source = src.SampledHandle,
            Destination = gpuBuffer.StorageReadWriteHandle,
            Sampler = sampler.Handle
        };

        commandBuffer.Upload(constants, 0, new()
        {
            Pointer = (nint)(&data),
            SizeInBytes = (uint)sizeof(Constants)
        });
        commandBuffer.Barrier(BarrierStages.Copy, BarrierStages.ComputeShading);

        if (srcLayout is not TextureLayout.Sampled)
        {
            commandBuffer.Transition(src, default, srcLayout, TextureLayout.Sampled);
        }

        ThreadGroup threadGroup = computePipeline.Desc.ComputeShader.Desc.ThreadGroup;

        commandBuffer.SetPipeline(computePipeline);
        commandBuffer.SetConstantBuffer(constants, 0);
        commandBuffer.Dispatch((width + threadGroup.X - 1) / threadGroup.X, (height + threadGroup.Y - 1) / threadGroup.Y, 1);

        commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.Copy);
        commandBuffer.CopyBuffer(gpuBuffer, 0, cpuBuffer, 0, ViewHelper.SizeInBytes(width, height));

        if (srcLayout is not TextureLayout.Sampled)
        {
            commandBuffer.Transition(src, default, TextureLayout.Sampled, srcLayout);
        }

        commandBuffer.Submit(waits).Wait();
    }

    protected override void Destroy()
    {
        foreach (ViewPresenter presenter in presenters.ToArray())
        {
            presenter.Release();
        }
        presenters.Clear();

        graphicsPipeline.Dispose();
        computePipeline.Dispose();
        constants.Dispose();
        sampler.Dispose();
    }
}

[StructLayout(LayoutKind.Explicit, Size = 32)]
file struct Constants
{
    [FieldOffset(0)]
    public uint Width;

    [FieldOffset(4)]
    public uint Height;

    [FieldOffset(8)]
    public ResourceHandle Source;

    [FieldOffset(16)]
    public ResourceHandle Destination;

    [FieldOffset(24)]
    public ResourceHandle Sampler;
}
