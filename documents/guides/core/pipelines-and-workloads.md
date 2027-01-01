---
title: '@guides.core.pipelines.title'
description: '@guides.core.pipelines.description'
---

<h1 id="pipelines-and-workloads"><resource key="guides.core.pipelines.title"></resource></h1>
<p><resource key="guides.core.pipelines.description"></resource></p>

<h2 id="graphics-passes"><resource key="guides.core.pipelines.graphics.title"></resource></h2>
<p>
    <resource key="guides.core.pipelines.graphics.body">
        <slot name="graphicsPipeline"><a class="xref" href="xref:Zenith.NET.GraphicsPipeline"><code>GraphicsPipeline</code></a></slot>
        <slot name="attachmentFormats"><a class="xref" href="xref:Zenith.NET.AttachmentFormats"><code>AttachmentFormats</code></a></slot>
        <slot name="renderState"><a class="xref" href="xref:Zenith.NET.RenderState"><code>RenderState</code></a></slot>
        <slot name="beginRenderPass"><a class="xref" href="xref:Zenith.NET.CommandBuffer.BeginRenderPass(System.ReadOnlySpan{Zenith.NET.ColorAttachment},System.Nullable{Zenith.NET.DepthStencilAttachment})"><code>BeginRenderPass</code></a></slot>
        <slot name="setPipeline"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetPipeline*"><code>SetPipeline</code></a></slot>
    </resource>
</p>

```csharp
GraphicsPipeline graphicsPipeline = context.CreateGraphicsPipeline(new()
{
    VertexShader = vertexShader,
    FragmentShader = fragmentShader,
    InputLayouts = [inputLayout],
    PrimitiveTopology = PrimitiveTopology.TriangleList,
    AttachmentFormats = new()
    {
        ColorFormats = [colorTarget.Desc.Format],
        DepthStencilFormat = depthTarget.Desc.Format,
        SampleCount = SampleCount.Count1
    },
    RenderState = new()
    {
        Rasterizer = RasterizerState.CullBack(),
        DepthStencil = DepthStencilState.DepthReadWrite(),
        Blend = BlendState.Opaque()
    }
});

commandBuffer.Transition(colorTarget, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.Transition(depthTarget, default, TextureLayout.Undefined, TextureLayout.DepthStencilAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(colorTarget, clearColor)], DepthStencilAttachment.Clear(depthTarget, 1.0f, 0));

commandBuffer.SetPipeline(graphicsPipeline);
commandBuffer.SetVertexBuffer(vertexBuffer, 0, 0);
commandBuffer.SetIndexBuffer(indexBuffer, 0, IndexFormat.UInt32);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.DrawIndexed(indexCount, instanceCount, 0, 0, 0);

commandBuffer.EndRenderPass();
```

<h2 id="compute-pipelines"><resource key="guides.core.pipelines.compute.title"></resource></h2>
<p>
    <resource key="guides.core.pipelines.compute.body">
        <slot name="computePipeline"><a class="xref" href="xref:Zenith.NET.ComputePipeline"><code>ComputePipeline</code></a></slot>
        <slot name="threadGroup"><a class="xref" href="xref:Zenith.NET.ShaderDesc.ThreadGroup"><code>ShaderDesc.ThreadGroup</code></a></slot>
        <slot name="dispatch"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Dispatch(System.UInt32,System.UInt32,System.UInt32)"><code>Dispatch</code></a></slot>
    </resource>
</p>

```csharp
ComputePipeline computePipeline = context.CreateComputePipeline(new()
{
    ComputeShader = computeShader
});

ThreadGroup group = computeShader.Desc.ThreadGroup;
uint groupCountX = (width + group.X - 1) / group.X;
uint groupCountY = (height + group.Y - 1) / group.Y;

commandBuffer.SetPipeline(computePipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.Dispatch(groupCountX, groupCountY, 1);
```

<h2 id="ray-tracing"><resource key="guides.core.pipelines.rayTracing.title"></resource></h2>
<p>
    <resource key="guides.core.pipelines.rayTracing.body">
        <slot name="supported"><a class="xref" href="xref:Zenith.NET.Capabilities.RayTracingSupported"><code>Capabilities.RayTracingSupported</code></a></slot>
        <slot name="blas"><a class="xref" href="xref:Zenith.NET.BottomLevelAccelerationStructure"><code>BottomLevelAccelerationStructure</code></a></slot>
        <slot name="tlas"><a class="xref" href="xref:Zenith.NET.TopLevelAccelerationStructure"><code>TopLevelAccelerationStructure</code></a></slot>
        <slot name="handle"><a class="xref" href="xref:Zenith.NET.TopLevelAccelerationStructure.Handle"><code>Handle</code></a></slot>
        <slot name="allowUpdate"><a class="xref" href="xref:Zenith.NET.AccelerationStructureBuildFlags.AllowUpdate"><code>AllowUpdate</code></a></slot>
        <slot name="update"><a class="xref" href="xref:Zenith.NET.CommandBuffer.UpdateAccelerationStructure*"><code>UpdateAccelerationStructure</code></a></slot>
        <slot name="rayQuery"><code>RayQuery</code></slot>
    </resource>
</p>

# [C#](#tab/rt-csharp)

```csharp
[StructLayout(LayoutKind.Explicit, Size = 16)]
file struct Constants
{
    [FieldOffset(0)]
    public ResourceHandle Scene;
}

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();

BottomLevelAccelerationStructure blas = commandBuffer.BuildAccelerationStructure(new BottomLevelAccelerationStructureDesc
{
    Geometries =
    [
        RayTracingGeometry.Triangles(new()
        {
            VertexBuffer = vertexBuffer,
            VertexCount = vertexCount,
            VertexStrideInBytes = (uint)sizeof(Vector3),
            IndexBuffer = indexBuffer,
            IndexFormat = IndexFormat.UInt32,
            IndexCount = indexCount,
            Transform = Matrix4x4.Identity
        }, isOpaque: true)
    ],
    BuildFlags = AccelerationStructureBuildFlags.PreferFastTrace
});

TopLevelAccelerationStructure tlas = commandBuffer.BuildAccelerationStructure(new TopLevelAccelerationStructureDesc
{
    Instances =
    [
        new()
        {
            AccelerationStructure = blas,
            InstanceId = 0,
            VisibilityMask = 0xFF,
            Transform = Matrix4x4.Identity
        }
    ],
    BuildFlags = AccelerationStructureBuildFlags.PreferFastTrace | AccelerationStructureBuildFlags.AllowUpdate
});

commandBuffer.Submit().Wait();

Constants constants = new()
{
    Scene = tlas.Handle
};

constantBuffer.Upload(0, new()
{
    Pointer = (nint)(&constants),
    SizeInBytes = (uint)sizeof(Constants)
});
```

# [Slang](#tab/rt-slang)

```slang
struct Constants
{
    DescriptorHandle<RaytracingAccelerationStructure> Scene;
};

ConstantBuffer<Constants> constants;

float TraceDistance(float3 origin, float3 direction)
{
    RayDesc ray;
    ray.Origin = origin;
    ray.Direction = direction;
    ray.TMin = 0.001;
    ray.TMax = 1000.0;

    RayQuery<RAY_FLAG_NONE> query;
    query.TraceRayInline(constants.Scene, RAY_FLAG_NONE, 0xFF, ray);
    while (query.Proceed())
    {
    }

    if (query.CommittedStatus() == COMMITTED_TRIANGLE_HIT)
    {
        return query.CommittedRayT();
    }

    return -1.0;
}
```

***

<h2 id="mesh-shading"><resource key="guides.core.pipelines.meshShading.title"></resource></h2>
<p>
    <resource key="guides.core.pipelines.meshShading.body">
        <slot name="supported"><a class="xref" href="xref:Zenith.NET.Capabilities.MeshShadingSupported"><code>Capabilities.MeshShadingSupported</code></a></slot>
        <slot name="pipeline"><a class="xref" href="xref:Zenith.NET.MeshShadingPipeline"><code>MeshShadingPipeline</code></a></slot>
        <slot name="taskShader"><a class="xref" href="xref:Zenith.NET.MeshShadingPipelineDesc.TaskShader"><code>TaskShader</code></a></slot>
        <slot name="meshShader"><a class="xref" href="xref:Zenith.NET.MeshShadingPipelineDesc.MeshShader"><code>MeshShader</code></a></slot>
        <slot name="fragmentShader"><a class="xref" href="xref:Zenith.NET.MeshShadingPipelineDesc.FragmentShader"><code>FragmentShader</code></a></slot>
        <slot name="dispatchMesh"><a class="xref" href="xref:Zenith.NET.CommandBuffer.DispatchMesh(System.UInt32,System.UInt32,System.UInt32)"><code>DispatchMesh</code></a></slot>
    </resource>
</p>

```csharp
MeshShadingPipeline meshPipeline = context.CreateMeshShadingPipeline(new()
{
    TaskShader = taskShader,
    MeshShader = meshShader,
    FragmentShader = fragmentShader,
    PrimitiveTopology = PrimitiveTopology.TriangleList,
    AttachmentFormats = new()
    {
        ColorFormats = [colorTarget.Desc.Format],
        DepthStencilFormat = depthTarget.Desc.Format,
        SampleCount = SampleCount.Count1
    },
    RenderState = new()
    {
        Rasterizer = RasterizerState.CullBack(),
        DepthStencil = DepthStencilState.DepthReadWrite(),
        Blend = BlendState.Opaque()
    }
});

commandBuffer.Transition(colorTarget, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.Transition(depthTarget, default, TextureLayout.Undefined, TextureLayout.DepthStencilAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(colorTarget, clearColor)], DepthStencilAttachment.Clear(depthTarget, 1.0f, 0));
commandBuffer.SetPipeline(meshPipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.DispatchMesh(taskGroupCount, 1, 1);
commandBuffer.EndRenderPass();
```

<h2 id="indirect-workloads"><resource key="guides.core.pipelines.indirect.title"></resource></h2>
<p>
    <resource key="guides.core.pipelines.indirect.body">
        <slot name="indirectUsage"><a class="xref" href="xref:Zenith.NET.BufferUsages.Indirect"><code>BufferUsages.Indirect</code></a></slot>
        <slot name="drawIndirect"><a class="xref" href="xref:Zenith.NET.CommandBuffer.DrawIndirect(Zenith.NET.Buffer,System.UInt32,System.UInt32)"><code>DrawIndirect</code></a></slot>
        <slot name="drawIndexedIndirect"><a class="xref" href="xref:Zenith.NET.CommandBuffer.DrawIndexedIndirect(Zenith.NET.Buffer,System.UInt32,System.UInt32)"><code>DrawIndexedIndirect</code></a></slot>
        <slot name="dispatchIndirect"><a class="xref" href="xref:Zenith.NET.CommandBuffer.DispatchIndirect(Zenith.NET.Buffer,System.UInt32)"><code>DispatchIndirect</code></a></slot>
        <slot name="dispatchMeshIndirect"><a class="xref" href="xref:Zenith.NET.CommandBuffer.DispatchMeshIndirect(Zenith.NET.Buffer,System.UInt32,System.UInt32)"><code>DispatchMeshIndirect</code></a></slot>
    </resource>
</p>

```csharp
Buffer indirectBuffer = context.CreateBuffer(BufferDesc.Indirect((uint)sizeof(IndirectDrawIndexedArgs)));

IndirectDrawIndexedArgs args = new()
{
    IndexCount = indexCount,
    InstanceCount = instanceCount
};

indirectBuffer.Upload(0, new()
{
    Pointer = (nint)(&args),
    SizeInBytes = (uint)sizeof(IndirectDrawIndexedArgs)
});

commandBuffer.Transition(colorTarget, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.Transition(depthTarget, default, TextureLayout.Undefined, TextureLayout.DepthStencilAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(colorTarget, clearColor)], DepthStencilAttachment.Clear(depthTarget, 1.0f, 0));
commandBuffer.SetPipeline(graphicsPipeline);
commandBuffer.SetVertexBuffer(vertexBuffer, 0, 0);
commandBuffer.SetIndexBuffer(indexBuffer, 0, IndexFormat.UInt32);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.DrawIndexedIndirect(indirectBuffer, 0, 1);
commandBuffer.EndRenderPass();
```

<h2 id="queries"><resource key="guides.core.pipelines.queries.title"></resource></h2>
<p>
    <resource key="guides.core.pipelines.queries.body">
        <slot name="queryHeap"><a class="xref" href="xref:Zenith.NET.QueryHeap"><code>QueryHeap</code></a></slot>
        <slot name="beginQuery"><a class="xref" href="xref:Zenith.NET.CommandBuffer.BeginQuery(Zenith.NET.QueryHeap,System.UInt32)"><code>BeginQuery</code></a></slot>
        <slot name="endQuery"><a class="xref" href="xref:Zenith.NET.CommandBuffer.EndQuery(Zenith.NET.QueryHeap,System.UInt32)"><code>EndQuery</code></a></slot>
        <slot name="writeTimestamp"><a class="xref" href="xref:Zenith.NET.CommandBuffer.WriteTimestamp(Zenith.NET.QueryHeap,System.UInt32)"><code>WriteTimestamp</code></a></slot>
        <slot name="getResults"><a class="xref" href="xref:Zenith.NET.QueryHeap.GetResults(System.Span{System.UInt64},System.UInt32)"><code>GetResults</code></a></slot>
        <slot name="getElapsed"><a class="xref" href="xref:Zenith.NET.CommandQueue.GetElapsedNanoseconds(System.UInt64,System.UInt64)"><code>GetElapsedNanoseconds</code></a></slot>
    </resource>
</p>

```csharp
using QueryHeap timestamps = context.CreateQueryHeap(new()
{
    Type = QueryType.Timestamp,
    Count = 2
});

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
commandBuffer.WriteTimestamp(timestamps, 0);
commandBuffer.SetPipeline(computePipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.Dispatch(groupCountX, groupCountY, 1);
commandBuffer.WriteTimestamp(timestamps, 1);
commandBuffer.Submit().Wait();

Span<ulong> results = stackalloc ulong[2];
timestamps.GetResults(results, 0);

double elapsedNanoseconds = context.GraphicsQueue.GetElapsedNanoseconds(results[0], results[1]);
```
