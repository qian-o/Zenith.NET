---
title: '@guides.views.architecture.title'
description: '@guides.views.architecture.description'
---

<h1 id="views-architecture"><resource key="guides.views.architecture.title"></resource></h1>
<p><resource key="guides.views.architecture.description"></resource></p>

<h2 id="initialization-and-presentation"><resource key="guides.views.architecture.model.title"></resource></h2>
<p>
    <resource key="guides.views.architecture.model.body">
        <slot name="zenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>ZenithView</code></a></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
    </resource>
</p>
<p>
    <resource key="guides.views.architecture.present.body">
        <slot name="package"><a href="~/api/Zenith.NET.Views.yml"><code>Zenith.NET.Views</code></a></slot>
        <slot name="init"><code>InitializeViews</code></slot>
        <slot name="graphicsContext"><a class="xref" href="xref:Zenith.NET.GraphicsContext"><code>GraphicsContext</code></a></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="zenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>ZenithView</code></a></slot>
        <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
        <slot name="textureLayout"><a class="xref" href="xref:Zenith.NET.TextureLayout"><code>TextureLayout</code></a></slot>
        <slot name="submission"><a class="xref" href="xref:Zenith.NET.Submission"><code>Submission</code></a></slot>
    </resource>
</p>

```mermaid
sequenceDiagram
    participant App as Application
    participant Context as GraphicsContext
    participant View as ZenithView
    App->>Context: InitializeViews()
    App->>Context: Submit() -> Submission
    App->>View: Present(texture, layout, submission)
```

```csharp
using Zenith.NET;
using Zenith.NET.Views;

context.InitializeViews();

Texture renderTexture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, width, height, 1, SampleCount.Count1));

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();

commandBuffer.Transition(renderTexture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);

commandBuffer.BeginRenderPass([ColorAttachment.Clear(renderTexture, new(0.05f, 0.12f, 0.22f, 1.0f))], null);
commandBuffer.EndRenderPass();

Submission submission = commandBuffer.Submit();
view.Present(renderTexture, TextureLayout.ColorAttachment, submission);
```

<h2 id="rules-and-lifecycle"><resource key="guides.views.architecture.contract.title"></resource></h2>
<ul>
    <li>
        <resource key="guides.views.architecture.contract.texture">
            <slot name="sampledUsage"><a class="xref" href="xref:Zenith.NET.TextureUsages.Sampled"><code>TextureUsages.Sampled</code></a></slot>
            <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.views.architecture.contract.layout">
            <slot name="textureLayout"><a class="xref" href="xref:Zenith.NET.TextureLayout"><code>TextureLayout</code></a></slot>
            <slot name="submission"><a class="xref" href="xref:Zenith.NET.Submission"><code>Submission</code></a></slot>
            <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.views.architecture.contract.thread">
            <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
            <slot name="submission"><a class="xref" href="xref:Zenith.NET.Submission"><code>Submission</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.views.architecture.contract.lifecycle">
            <slot name="graphicsContext"><a class="xref" href="xref:Zenith.NET.GraphicsContext"><code>GraphicsContext</code></a></slot>
            <slot name="waitIdle"><a class="xref" href="xref:Zenith.NET.GraphicsContext.WaitIdle"><code>WaitIdle</code></a></slot>
            <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        </resource>
    </li>
</ul>

<h2 id="views-vs-swapchain"><resource key="guides.views.architecture.comparison.title"></resource></h2>
<p>
    <resource key="guides.views.architecture.comparison.body">
        <slot name="zenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>ZenithView</code></a></slot>
        <slot name="surface"><a class="xref" href="xref:Zenith.NET.Surface"><code>Surface</code></a></slot>
        <slot name="swapChain"><a class="xref" href="xref:Zenith.NET.SwapChain"><code>SwapChain</code></a></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="superResolution"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.SuperResolution"><code>SuperResolution</code></a></slot>
        <slot name="rayReconstruction"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstruction"><code>RayReconstruction</code></a></slot>
        <slot name="frameGeneration"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGeneration"><code>FrameGeneration</code></a></slot>
        <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
    </resource>
</p>

<table>
    <thead>
        <tr>
            <th><resource key="guides.views.architecture.comparison.table.aspect"></resource></th>
            <th><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>ZenithView</code></a></th>
            <th><a class="xref" href="xref:Zenith.NET.Surface"><code>Surface</code></a> + <a class="xref" href="xref:Zenith.NET.SwapChain"><code>SwapChain</code></a></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><resource key="guides.views.architecture.comparison.table.host"></resource></td>
            <td><resource key="guides.views.architecture.comparison.table.viewsHost"></resource></td>
            <td><resource key="guides.views.architecture.comparison.table.swapChainHost"></resource></td>
        </tr>
        <tr>
            <td><resource key="guides.views.architecture.comparison.table.target"></resource></td>
            <td>
                <resource key="guides.views.architecture.comparison.table.viewsTarget">
                    <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
                    <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
                </resource>
            </td>
            <td>
                <resource key="guides.views.architecture.comparison.table.swapChainTarget">
                    <slot name="drawable"><a class="xref" href="xref:Zenith.NET.SwapChain.Drawable"><code>SwapChain.Drawable</code></a></slot>
                    <slot name="resize"><a class="xref" href="xref:Zenith.NET.SwapChain.Resize(System.UInt32,System.UInt32)"><code>SwapChain.Resize</code></a></slot>
                </resource>
            </td>
        </tr>
        <tr>
            <td><resource key="guides.views.architecture.comparison.table.pacing"></resource></td>
            <td>
                <resource key="guides.views.architecture.comparison.table.viewsPacing">
                    <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
                </resource>
            </td>
            <td>
                <resource key="guides.views.architecture.comparison.table.swapChainPacing">
                    <slot name="swapChainPresent"><a class="xref" href="xref:Zenith.NET.SwapChain.Present"><code>SwapChain.Present</code></a></slot>
                    <slot name="vsync"><a class="xref" href="xref:Zenith.NET.SwapChainDesc.IsVerticalSyncEnabled"><code>IsVerticalSyncEnabled</code></a></slot>
                </resource>
            </td>
        </tr>
        <tr>
            <td><resource key="guides.views.architecture.comparison.table.upscaling"></resource></td>
            <td>
                <resource key="guides.views.architecture.comparison.table.viewsUpscaling">
                    <slot name="frameGeneration"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGeneration"><code>FrameGeneration</code></a></slot>
                    <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
                </resource>
            </td>
            <td>
                <resource key="guides.views.architecture.comparison.table.swapChainUpscaling">
                    <slot name="fgSwapChain"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain"><code>FrameGenerationSwapChain</code></a></slot>
                </resource>
            </td>
        </tr>
    </tbody>
</table>
