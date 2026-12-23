using System.Runtime.InteropServices;

namespace Zenith.NET.Views;

internal unsafe partial class ViewBridge : DisposableObject
{
    private readonly Lock @lock = new();
    private readonly Buffer constants;
    private readonly Sampler sampler;
    private readonly ComputePipeline computePipeline;
    private readonly Dictionary<PixelFormat, GraphicsPipeline> graphicsPipelines = [];

    public ViewBridge(GraphicsContext context)
    {
        Context = context;

        constants = context.CreateBuffer(BufferDesc.Constant((uint)sizeof(Constants)));
        sampler = context.CreateSampler(SamplerDesc.LinearClamp());

        using Shader computeShader = context.CreateShader(BlitBufferCS(context.GraphicsApi));
        computePipeline = context.CreateComputePipeline(new() { ComputeShader = computeShader });
    }

    public GraphicsContext Context { get; }

    public void Blit(CommandBuffer commandBuffer, Texture src, Buffer dst, uint width, uint height, bool rgba)
    {
        Constants data = new()
        {
            Width = width,
            Height = height,
            Rgba = rgba ? 1u : 0u,
            Source = src.SampledHandle,
            Destination = dst.StorageReadWriteHandle,
            Sampler = sampler.Handle
        };

        commandBuffer.Upload(constants, 0, new()
        {
            Pointer = (nint)(&data),
            SizeInBytes = (uint)sizeof(Constants)
        });
        commandBuffer.Barrier(BarrierStages.Copy, BarrierStages.ComputeShading);

        ThreadGroup threadGroup = computePipeline.Desc.ComputeShader.Desc.ThreadGroup;

        commandBuffer.SetPipeline(computePipeline);
        commandBuffer.SetConstantBuffer(constants, 0);
        commandBuffer.Dispatch((width + threadGroup.X - 1) / threadGroup.X, (height + threadGroup.Y - 1) / threadGroup.Y, 1);
    }

    public void Blit(CommandBuffer commandBuffer, Texture src, Texture dst)
    {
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

        GraphicsPipeline pipeline = GetPipeline(dst.Desc.Format);

        commandBuffer.BeginRenderPass([ColorAttachment.DontCare(dst)], null);
        commandBuffer.SetPipeline(pipeline);
        commandBuffer.SetConstantBuffer(constants, 0);
        commandBuffer.Draw(3, 1, 0, 0);
        commandBuffer.EndRenderPass();
    }

    protected override void Destroy()
    {
        foreach (GraphicsPipeline pipeline in graphicsPipelines.Values)
        {
            pipeline.Dispose();
        }
        graphicsPipelines.Clear();

        computePipeline.Dispose();
        sampler.Dispose();
        constants.Dispose();
    }

    private GraphicsPipeline GetPipeline(PixelFormat format)
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (!graphicsPipelines.TryGetValue(format, out GraphicsPipeline? pipeline))
        {
            using Shader vertexShader = Context.CreateShader(BlitTextureVS(Context.GraphicsApi));
            using Shader fragmentShader = Context.CreateShader(BlitTextureFS(Context.GraphicsApi));

            pipeline = Context.CreateGraphicsPipeline(new()
            {
                VertexShader = vertexShader,
                FragmentShader = fragmentShader,
                InputLayouts = [],
                PrimitiveTopology = PrimitiveTopology.TriangleList,
                AttachmentFormats = new()
                {
                    ColorFormats = [format],
                    SampleCount = SampleCount.Count1
                },
                RenderState = new()
                {
                    Rasterizer = RasterizerState.CullNone(),
                    DepthStencil = DepthStencilState.DepthNone(),
                    Blend = BlendState.Opaque()
                }
            });

            graphicsPipelines[format] = pipeline;
        }

        return pipeline;
    }
}

[StructLayout(LayoutKind.Explicit, Size = 48)]
file struct Constants
{
    [FieldOffset(0)]
    public uint Width;

    [FieldOffset(4)]
    public uint Height;

    [FieldOffset(8)]
    public uint Rgba;

    [FieldOffset(16)]
    public ResourceHandle Source;

    [FieldOffset(24)]
    public ResourceHandle Destination;

    [FieldOffset(32)]
    public ResourceHandle Sampler;
}
