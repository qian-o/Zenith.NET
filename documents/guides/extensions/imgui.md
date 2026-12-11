---
title: '@guides.extensions.imGui.title'
description: '@guides.extensions.imGui.description'
---

<h1 id="imgui">
    <resource key="guides.extensions.imGui.title"></resource>
</h1>
<p>
    <resource key="guides.extensions.imGui.description"></resource>
</p>

<h2 id="platform-and-initialization">
    <resource key="guides.extensions.imGui.setup.title"></resource>
</h2>
<p>
    <resource key="guides.extensions.imGui.setup.body">
        <slot name="package"><a href="~/api/Zenith.NET.Extensions.ImGui.yml"><code>Zenith.NET.Extensions.ImGui</code></a></slot>
        <slot name="platform"><a class="xref" href="xref:Zenith.NET.Extensions.ImGui.IImGuiPlatform"><code>IImGuiPlatform</code></a></slot>
        <slot name="inputArgs"><a class="xref" href="xref:Zenith.NET.Extensions.ImGui.ImGuiInputArgs"><code>ImGuiInputArgs</code></a></slot>
        <slot name="attachmentFormats"><a class="xref" href="xref:Zenith.NET.AttachmentFormats"><code>AttachmentFormats</code></a></slot>
        <slot name="colorSpace"><a class="xref" href="xref:Zenith.NET.Extensions.ImGui.ImGuiColorSpace"><code>ImGuiColorSpace</code></a></slot>
        <slot name="init"><code>InitializeImGui</code></slot>
    </resource>
</p>

```csharp
using Hexa.NET.ImGui;
using Zenith.NET;
using Zenith.NET.Extensions.ImGui;

context.InitializeImGui(platform, new()
{
    ColorFormats = [PixelFormat.B8G8R8A8UNorm],
    SampleCount = SampleCount.Count1
}, ImGuiColorSpace.Legacy);
```

<h2 id="frame-loop">
    <resource key="guides.extensions.imGui.frame.title"></resource>
</h2>
<p>
    <resource key="guides.extensions.imGui.frame.body">
        <slot name="begin"><code>BeginImGuiFrame</code></slot>
        <slot name="end"><code>EndImGuiFrame</code></slot>
        <slot name="colorAttachment"><a class="xref" href="xref:Zenith.NET.TextureLayout.ColorAttachment"><code>TextureLayout.ColorAttachment</code></a></slot>
        <slot name="load"><a class="xref" href="xref:Zenith.NET.ColorAttachment.Load(Zenith.NET.Texture)"><code>ColorAttachment.Load</code></a></slot>
        <slot name="clear"><a class="xref" href="xref:Zenith.NET.ColorAttachment.Clear(Zenith.NET.Texture,System.Numerics.Vector4)"><code>ColorAttachment.Clear</code></a></slot>
    </resource>
</p>

```csharp
context.BeginImGuiFrame(deltaSeconds, logicalWidth, logicalHeight, dpiScale);

if (ImGui.Begin("Inspector"))
{
    ImGui.Text($"GPU: {context.Capabilities.DeviceName}");
    ImGui.SliderFloat("Exposure", ref exposure, 0.1f, 4.0f);
}

ImGui.End();

context.EndImGuiFrame(commandBuffer, ColorAttachment.Load(drawable));
```

<h2 id="texture-bindings">
    <resource key="guides.extensions.imGui.textures.title"></resource>
</h2>
<p>
    <resource key="guides.extensions.imGui.textures.body">
        <slot name="binding"><code>ImGuiBinding</code></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="textureView"><a class="xref" href="xref:Zenith.NET.TextureView"><code>TextureView</code></a></slot>
        <slot name="textureRef"><code>ImTextureRef</code></slot>
        <slot name="image"><code>ImGui.Image</code></slot>
        <slot name="end"><code>EndImGuiFrame</code></slot>
        <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
    </resource>
</p>

```csharp
ImGui.Image(previewTexture.ImGuiBinding, new(256.0f, 256.0f));
```
