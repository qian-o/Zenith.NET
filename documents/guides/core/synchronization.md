---
title: '@coreSync.title'
description: '@coreSync.description'
---

<h1 id="synchronization-and-presentation">
    <resource key="coreSync.title"></resource>
</h1>
<p>
    <resource key="coreSync.description"></resource>
</p>

<h2 id="synchronization-primitives">
    <resource key="coreSync.primitives.title"></resource>
</h2>
<p>
    <resource key="coreSync.primitives.body"></resource>
</p>

```mermaid
flowchart LR
    Dep["GPU Dependency"] -->|"Same-Queue Stages"| Barrier["CommandBuffer.Barrier"]
    Dep -->|"Same-Queue Layout"| Transition["CommandBuffer.Transition"]
    Dep -->|"Cross-Queue / CPU"| Submission["Submission · WaitIdle"]
```

<table>
    <thead>
        <tr>
            <th><resource key="coreSync.primitives.table.scenario"></resource></th>
            <th><resource key="coreSync.primitives.table.primitive"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><resource key="coreSync.primitives.table.stages"></resource></td>
            <td><a class="xref" href="xref:Zenith.NET.CommandBuffer.Barrier(Zenith.NET.BarrierStages,Zenith.NET.BarrierStages)"><code>CommandBuffer.Barrier</code></a></td>
        </tr>
        <tr>
            <td><resource key="coreSync.primitives.table.layout"></resource></td>
            <td><a class="xref" href="xref:Zenith.NET.CommandBuffer.Transition(Zenith.NET.Texture,Zenith.NET.TextureSubresource,Zenith.NET.TextureLayout,Zenith.NET.TextureLayout)"><code>CommandBuffer.Transition</code></a></td>
        </tr>
        <tr>
            <td><resource key="coreSync.primitives.table.crossQueue"></resource></td>
            <td><resource key="coreSync.primitives.table.crossQueueApi"><slot name="submission"><a class="xref" href="xref:Zenith.NET.Submission"><code>Submission</code></a></slot><slot name="submit"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Submit(System.ReadOnlySpan{Zenith.NET.Submission})"><code>Submit(waits)</code></a></slot></resource></td>
        </tr>
        <tr>
            <td><resource key="coreSync.primitives.table.cpuWait"></resource></td>
            <td><a class="xref" href="xref:Zenith.NET.Submission.Wait"><code>Submission.Wait</code></a> / <a class="xref" href="xref:Zenith.NET.CommandQueue.WaitIdle"><code>CommandQueue.WaitIdle</code></a> / <a class="xref" href="xref:Zenith.NET.GraphicsContext.WaitIdle"><code>GraphicsContext.WaitIdle</code></a></td>
        </tr>
    </tbody>
</table>

<h2 id="barriers-and-transitions">
    <resource key="coreSync.barriers.title"></resource>
</h2>
<p>
    <resource key="coreSync.barriers.body">
        <slot name="barrier"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Barrier(Zenith.NET.BarrierStages,Zenith.NET.BarrierStages)"><code>Barrier</code></a></slot>
        <slot name="transition"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Transition(Zenith.NET.Texture,Zenith.NET.TextureSubresource,Zenith.NET.TextureLayout,Zenith.NET.TextureLayout)"><code>Transition</code></a></slot>
        <slot name="undefined"><a class="xref" href="xref:Zenith.NET.TextureLayout.Undefined"><code>TextureLayout.Undefined</code></a></slot>
    </resource>
</p>

```csharp
commandBuffer.Transition(outputTexture, default, TextureLayout.Undefined, TextureLayout.Storage);

commandBuffer.SetPipeline(writePipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.Dispatch(groupCountX, groupCountY, 1);

commandBuffer.Barrier(BarrierStages.ComputeShading, BarrierStages.ComputeShading);

commandBuffer.SetPipeline(filterPipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.Dispatch(groupCountX, groupCountY, 1);

commandBuffer.Transition(outputTexture, default, TextureLayout.Storage, TextureLayout.Sampled);
```

<aside class="geist-callout geist-callout-warn">
    <p>
        <resource key="coreSync.barriers.undefinedWarning">
            <slot name="undefined"><a class="xref" href="xref:Zenith.NET.TextureLayout.Undefined"><code>TextureLayout.Undefined</code></a></slot>
        </resource>
    </p>
</aside>

<h2 id="submissions-and-waiting">
    <resource key="coreSync.submissions.title"></resource>
</h2>
<p>
    <resource key="coreSync.submissions.body">
        <slot name="submit"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Submit(System.ReadOnlySpan{Zenith.NET.Submission})"><code>Submit</code></a></slot>
        <slot name="submission"><a class="xref" href="xref:Zenith.NET.Submission"><code>Submission</code></a></slot>
        <slot name="wait"><a class="xref" href="xref:Zenith.NET.Submission.Wait"><code>Wait</code></a></slot>
        <slot name="queueWaitIdle"><a class="xref" href="xref:Zenith.NET.CommandQueue.WaitIdle"><code>CommandQueue.WaitIdle</code></a></slot>
        <slot name="contextWaitIdle"><a class="xref" href="xref:Zenith.NET.GraphicsContext.WaitIdle"><code>GraphicsContext.WaitIdle</code></a></slot>
    </resource>
</p>

```csharp
CommandBuffer computeCommandBuffer = context.ComputeQueue.CommandBuffer();
Submission computed = computeCommandBuffer.Submit();

CommandBuffer graphicsCommandBuffer = context.GraphicsQueue.CommandBuffer();
Submission rendered = graphicsCommandBuffer.Submit(computed);

rendered.Wait();
```

<h2 id="native-presentation">
    <resource key="coreSync.presentation.title"></resource>
</h2>
<p>
    <resource key="coreSync.presentation.body">
        <slot name="surface"><a class="xref" href="xref:Zenith.NET.Surface"><code>Surface</code></a></slot>
        <slot name="swapChain"><a class="xref" href="xref:Zenith.NET.SwapChain"><code>SwapChain</code></a></slot>
        <slot name="viewsLink"><a href="~/guides/views/architecture.md"><resource key="views.title"></resource></a></slot>
    </resource>
</p>

<table>
    <thead>
        <tr>
            <th><resource key="coreSync.presentation.table.factory"></resource></th>
            <th><resource key="coreSync.presentation.table.handles"></resource></th>
            <th><resource key="coreSync.presentation.table.platform"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.Surface.Win32(System.IntPtr,System.UInt32,System.UInt32)"><code>Surface.Win32</code></a></td>
            <td><code>HWND</code></td>
            <td>Windows</td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.Surface.Apple(System.IntPtr,System.UInt32,System.UInt32)"><code>Surface.Apple</code></a></td>
            <td><code>CAMetalLayer</code></td>
            <td>macOS, iOS, Mac Catalyst</td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.Surface.Wayland(System.IntPtr,System.IntPtr,System.UInt32,System.UInt32)"><code>Surface.Wayland</code></a></td>
            <td><code>wl_display</code>, <code>wl_surface</code></td>
            <td>Linux Wayland</td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.Surface.Xlib(System.IntPtr,System.IntPtr,System.UInt32,System.UInt32)"><code>Surface.Xlib</code></a></td>
            <td><code>Display</code>, <code>Window</code></td>
            <td>Linux X11 / XWayland</td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.Surface.Android(System.IntPtr,System.UInt32,System.UInt32)"><code>Surface.Android</code></a></td>
            <td><code>ANativeWindow</code></td>
            <td>Android</td>
        </tr>
    </tbody>
</table>

<ul>
    <li>
        <resource key="coreSync.presentation.drawable">
            <slot name="drawable"><a class="xref" href="xref:Zenith.NET.SwapChain.Drawable"><code>SwapChain.Drawable</code></a></slot>
            <slot name="presentLayout"><a class="xref" href="xref:Zenith.NET.TextureLayout.Present"><code>TextureLayout.Present</code></a></slot>
            <slot name="present"><a class="xref" href="xref:Zenith.NET.SwapChain.Present"><code>SwapChain.Present</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="coreSync.presentation.queue">
            <slot name="swapChainQueue"><a class="xref" href="xref:Zenith.NET.SwapChain.Queue"><code>SwapChain.Queue</code></a></slot>
            <slot name="flag"><a class="xref" href="xref:Zenith.NET.SwapChainDesc.IsPresentQueueEnabled"><code>SwapChainDesc.IsPresentQueueEnabled</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="coreSync.presentation.resize">
            <slot name="resize"><a class="xref" href="xref:Zenith.NET.SwapChain.Resize(System.UInt32,System.UInt32)"><code>SwapChain.Resize</code></a></slot>
            <slot name="refresh"><a class="xref" href="xref:Zenith.NET.SwapChain.Refresh(Zenith.NET.Surface)"><code>SwapChain.Refresh</code></a></slot>
        </resource>
    </li>
</ul>

```csharp
CommandBuffer commandBuffer = swapChain.Queue.CommandBuffer();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(swapChain.Drawable, clearColor)], null);
commandBuffer.EndRenderPass();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Present);
commandBuffer.Submit().Wait();
swapChain.Present();

swapChain.Resize(width, height);
```
