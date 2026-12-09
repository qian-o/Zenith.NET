---
title: '@coreContext.title'
description: '@coreContext.description'
---

<h1 id="context-and-queues">
    <resource key="coreContext.title"></resource>
</h1>
<p>
    <resource key="coreContext.description"></resource>
</p>

<h2 id="creating-a-context">
    <resource key="coreContext.context.title"></resource>
</h2>
<p>
    <resource key="coreContext.context.body">
        <slot name="graphicsContext"><a class="xref" href="xref:Zenith.NET.GraphicsContext"><code>GraphicsContext</code></a></slot>
        <slot name="validationMessage"><a class="xref" href="xref:Zenith.NET.GraphicsContext.ValidationMessage"><code>ValidationMessage</code></a></slot>
        <slot name="capabilities"><a class="xref" href="xref:Zenith.NET.Capabilities"><code>Capabilities</code></a></slot>
    </resource>
</p>

```csharp
GraphicsContext context;
if (OperatingSystem.IsWindows())
{
    context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
}
else if (OperatingSystem.IsMacOS())
{
    context = GraphicsContext.CreateMetal(useValidationLayer: true);
}
else
{
    context = GraphicsContext.CreateVulkan(useValidationLayer: true);
}

context.ValidationMessage += static (_, args) => Console.WriteLine($"[{args.Severity}] {args.Message}");

Console.WriteLine($"GPU: {context.Capabilities.DeviceName} ({context.GraphicsApi})");
Console.WriteLine($"Ray Tracing: {context.Capabilities.RayTracingSupported}");
Console.WriteLine($"Mesh Shading: {context.Capabilities.MeshShadingSupported}");
```

<h2 id="command-queues">
    <resource key="coreContext.queues.title"></resource>
</h2>
<p>
    <resource key="coreContext.queues.body">
        <slot name="graphicsQueue"><a class="xref" href="xref:Zenith.NET.GraphicsContext.GraphicsQueue"><code>GraphicsQueue</code></a></slot>
    </resource>
</p>

<table>
    <thead>
        <tr>
            <th><resource key="coreContext.queues.table.queue"></resource></th>
            <th><resource key="coreContext.queues.table.work"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.GraphicsContext.GraphicsQueue"><code>GraphicsQueue</code></a></td>
            <td><resource key="coreContext.queues.table.graphics"></resource></td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.GraphicsContext.ComputeQueue"><code>ComputeQueue</code></a></td>
            <td><resource key="coreContext.queues.table.compute"></resource></td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.GraphicsContext.TransferQueue"><code>TransferQueue</code></a></td>
            <td><resource key="coreContext.queues.table.transfer"></resource></td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.GraphicsContext.PresentQueue"><code>PresentQueue</code></a></td>
            <td><resource key="coreContext.queues.table.present"><slot name="flag"><a class="xref" href="xref:Zenith.NET.SwapChainDesc.IsPresentQueueEnabled"><code>SwapChainDesc.IsPresentQueueEnabled</code></a></slot></resource></td>
        </tr>
    </tbody>
</table>

<h2 id="command-buffer-lifecycle">
    <resource key="coreContext.recording.title"></resource>
</h2>
<p>
    <resource key="coreContext.recording.body">
        <slot name="commandBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer"><code>CommandBuffer</code></a></slot>
        <slot name="submit"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Submit(System.ReadOnlySpan{Zenith.NET.TimelineValue})"><code>Submit</code></a></slot>
        <slot name="timelineValue"><a class="xref" href="xref:Zenith.NET.TimelineValue"><code>TimelineValue</code></a></slot>
    </resource>
</p>
<p>
    <resource key="coreContext.recording.pooling">
        <slot name="commandBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer"><code>CommandBuffer</code></a></slot>
        <slot name="submit"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Submit(System.ReadOnlySpan{Zenith.NET.TimelineValue})"><code>Submit</code></a></slot>
    </resource>
</p>

```mermaid
flowchart LR
    Queue["CommandQueue"] -->|"CommandBuffer()"| Buffer["CommandBuffer"]
    Buffer -->|"Submit()"| GPU["GPU Execution"]
    GPU -->|"Recycle"| Queue
```

```csharp
CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();

TimelineValue submitted = commandBuffer.Submit();
submitted.Wait();
```

<h2 id="debug-markers">
    <resource key="coreContext.debug.title"></resource>
</h2>
<p>
    <resource key="coreContext.debug.body">
        <slot name="name"><a class="xref" href="xref:Zenith.NET.GraphicsResource.Name"><code>Name</code></a></slot>
        <slot name="beginDebugEvent"><a class="xref" href="xref:Zenith.NET.CommandBuffer.BeginDebugEvent(System.String)"><code>BeginDebugEvent</code></a></slot>
        <slot name="endDebugEvent"><a class="xref" href="xref:Zenith.NET.CommandBuffer.EndDebugEvent"><code>EndDebugEvent</code></a></slot>
        <slot name="insertDebugMarker"><a class="xref" href="xref:Zenith.NET.CommandBuffer.InsertDebugMarker(System.String)"><code>InsertDebugMarker</code></a></slot>
    </resource>
</p>

```csharp
context.GraphicsQueue.Name = "Main Graphics";

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
commandBuffer.BeginDebugEvent("Frame Initialization");
commandBuffer.InsertDebugMarker("Warmup");
commandBuffer.EndDebugEvent();
commandBuffer.Submit().Wait();
```
