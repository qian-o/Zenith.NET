---
title: '@viewsArch.title'
description: '@viewsArch.description'
---

<h1 id="views-architecture">
    <resource key="viewsArch.title"></resource>
</h1>
<p>
    <resource key="viewsArch.description"></resource>
</p>

<h2 id="frame-lifecycle">
    <resource key="viewsArch.lifecycle.title"></resource>
</h2>
<p>
    <resource key="viewsArch.lifecycle.body">
        <slot name="iZenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>IZenithView</code></a></slot>
        <slot name="frameScheduler"><a class="xref" href="xref:Zenith.NET.Views.FrameScheduler"><code>FrameScheduler</code></a></slot>
        <slot name="updateRequested"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.UpdateRequested"><code>UpdateRequested</code></a></slot>
        <slot name="renderRequested"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.RenderRequested"><code>RenderRequested</code></a></slot>
    </resource>
</p>

```mermaid
sequenceDiagram
    participant Scheduler as FrameScheduler
    participant View as IZenithView
    participant App as Application
    Scheduler->>View: UI(Frame)
    Note over View: EnsureResources() & Transition(Undefined, ColorAttachment)
    View->>App: UpdateRequested(UpdateEventArgs)
    View->>App: RenderRequested(RenderEventArgs)
    Note over View: Submit() & Present()
```

<h2 id="handler-contract">
    <resource key="viewsArch.contract.title"></resource>
</h2>
<ul>
    <li>
        <resource key="viewsArch.contract.dimensions">
            <slot name="drawableDesc"><code>args.<a class="xref" href="xref:Zenith.NET.Views.RenderEventArgs.Drawable">Drawable</a>.<a class="xref" href="xref:Zenith.NET.Texture.Desc">Desc</a></code></slot>
            <slot name="drawableFormat"><a class="xref" href="xref:Zenith.NET.Views.ZenithViewHelper.DrawableFormat"><code>ZenithViewHelper.DrawableFormat</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="viewsArch.contract.layout">
            <slot name="undefined"><a class="xref" href="xref:Zenith.NET.TextureLayout.Undefined"><code>TextureLayout.Undefined</code></a></slot>
            <slot name="colorAttachment"><a class="xref" href="xref:Zenith.NET.TextureLayout.ColorAttachment"><code>TextureLayout.ColorAttachment</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="viewsArch.contract.ownership">
            <slot name="commandBuffer"><a class="xref" href="xref:Zenith.NET.Views.RenderEventArgs.CommandBuffer"><code>args.CommandBuffer</code></a></slot>
            <slot name="drawable"><a class="xref" href="xref:Zenith.NET.Views.RenderEventArgs.Drawable"><code>args.Drawable</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="viewsArch.contract.dispatcher">
            <slot name="ui"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.UI(System.Action)"><code>IZenithView.UI</code></a></slot>
        </resource>
    </li>
</ul>

<h2 id="views-vs-swapchain">
    <resource key="viewsArch.comparison.title"></resource>
</h2>
<table>
    <thead>
        <tr>
            <th><resource key="viewsArch.comparison.table.aspect"></resource></th>
            <th><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>IZenithView</code></a></th>
            <th><a class="xref" href="xref:Zenith.NET.Surface"><code>Surface</code></a> + <a class="xref" href="xref:Zenith.NET.SwapChain"><code>SwapChain</code></a></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><resource key="viewsArch.comparison.table.useCase"></resource></td>
            <td><resource key="viewsArch.comparison.table.viewsUseCase"></resource></td>
            <td><resource key="viewsArch.comparison.table.swapChainUseCase"></resource></td>
        </tr>
        <tr>
            <td><resource key="viewsArch.comparison.table.presentation"></resource></td>
            <td><resource key="viewsArch.comparison.table.viewsPresentation"></resource></td>
            <td><resource key="viewsArch.comparison.table.swapChainPresentation"><slot name="resize"><a class="xref" href="xref:Zenith.NET.SwapChain.Resize(System.UInt32,System.UInt32)"><code>Resize</code></a></slot><slot name="refresh"><a class="xref" href="xref:Zenith.NET.SwapChain.Refresh(Zenith.NET.Surface)"><code>Refresh</code></a></slot></resource></td>
        </tr>
        <tr>
            <td><resource key="viewsArch.comparison.table.frameGen"></resource></td>
            <td><resource key="viewsArch.comparison.table.viewsFrameGen"></resource></td>
            <td><resource key="viewsArch.comparison.table.swapChainFrameGen"><slot name="fgSwapChain"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain"><code>FrameGenerationSwapChain</code></a></slot></resource></td>
        </tr>
    </tbody>
</table>
