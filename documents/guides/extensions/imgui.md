---
title: '@extImGui.title'
description: '@extImGui.description'
---

<h1 id="imgui">
    <resource key="extImGui.title"></resource>
</h1>
<p>
    <resource key="extImGui.description"></resource>
</p>

<h2 id="platform-and-initialization">
    <resource key="extImGui.setup.title"></resource>
</h2>
<p>
    <resource key="extImGui.setup.body">
        <slot name="package"><code>Zenith.NET.Extensions.ImGui</code></slot>
        <slot name="platform"><a class="xref" href="xref:Zenith.NET.Extensions.ImGui.IImGuiPlatform"><code>IImGuiPlatform</code></a></slot>
        <slot name="inputArgs"><a class="xref" href="xref:Zenith.NET.Extensions.ImGui.ImGuiInputArgs"><code>ImGuiInputArgs</code></a></slot>
        <slot name="colorSpace"><a class="xref" href="xref:Zenith.NET.Extensions.ImGui.ImGuiColorSpace"><code>ImGuiColorSpace</code></a></slot>
        <slot name="handler"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Handlers/ImGuiHandler.cs"><code>ImGuiHandler.cs</code></a></slot>
    </resource>
</p>

```csharp
using Hexa.NET.ImGui;
using Zenith.NET;
using Zenith.NET.Extensions.ImGui;

// Initialize once per GraphicsContext with the render-target attachment format.
context.InitializeImGui(platform, new()
{
    ColorFormats = [PixelFormat.B8G8R8A8UNorm],
    SampleCount = SampleCount.Count1
}, ImGuiColorSpace.Legacy);
```

<h2 id="frame-loop">
    <resource key="extImGui.frame.title"></resource>
</h2>
<p>
    <resource key="extImGui.frame.body">
        <slot name="begin"><code>BeginImGuiFrame</code></slot>
        <slot name="end"><code>EndImGuiFrame</code></slot>
        <slot name="load"><a class="xref" href="xref:Zenith.NET.ColorAttachment.Load(Zenith.NET.Texture)"><code>ColorAttachment.Load</code></a></slot>
        <slot name="clear"><a class="xref" href="xref:Zenith.NET.ColorAttachment.Clear(Zenith.NET.Texture,System.Numerics.Vector4)"><code>ColorAttachment.Clear</code></a></slot>
    </resource>
</p>

```csharp
// During Update, build ImGui widgets.
context.BeginImGuiFrame(deltaSeconds, logicalWidth, logicalHeight, dpiScale);

if (ImGui.Begin("Inspector"))
{
    ImGui.Text($"GPU: {context.Capabilities.DeviceName}");
    ImGui.SliderFloat("Exposure", ref exposure, 0.1f, 4.0f);
}
ImGui.End();

// During Render, submit ImGui outside any active render pass with drawable in ColorAttachment layout.
context.EndImGuiFrame(commandBuffer, ColorAttachment.Load(drawable));
```

<aside class="geist-callout geist-callout-warn">
    <p>
        <resource key="extImGui.frame.passRule">
            <slot name="end"><code>EndImGuiFrame</code></slot>
            <slot name="colorAttachment"><a class="xref" href="xref:Zenith.NET.TextureLayout.ColorAttachment"><code>TextureLayout.ColorAttachment</code></a></slot>
        </resource>
    </p>
</aside>

<h2 id="texture-bindings">
    <resource key="extImGui.textures.title"></resource>
</h2>
<p>
    <resource key="extImGui.textures.body">
        <slot name="binding"><code>ImGuiBinding</code></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="textureView"><a class="xref" href="xref:Zenith.NET.TextureView"><code>TextureView</code></a></slot>
        <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
    </resource>
</p>

```csharp
// Ensure previewTexture is in TextureLayout.Sampled before EndImGuiFrame runs.
ImGui.Image(previewTexture.ImGuiBinding, new(256.0f, 256.0f));
```

<p>
    <resource key="extImGui.textures.sampleLink">
        <slot name="renderer"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/ImGuiRenderer.cs"><code>ImGuiRenderer.cs</code></a></slot>
    </resource>
</p>
