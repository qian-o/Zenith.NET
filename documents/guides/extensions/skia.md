---
title: '@guides.extensions.skia.title'
description: '@guides.extensions.skia.description'
---

<h1 id="skia">
    <resource key="guides.extensions.skia.title"></resource>
</h1>
<p>
    <resource key="guides.extensions.skia.description"></resource>
</p>

<h2 id="setup-and-drawing">
    <resource key="guides.extensions.skia.setup.title"></resource>
</h2>
<p>
    <resource key="guides.extensions.skia.setup.body">
        <slot name="package"><a href="~/api/Zenith.NET.Extensions.Skia.yml"><code>Zenith.NET.Extensions.Skia</code></a></slot>
        <slot name="init"><code>InitializeSkia</code></slot>
        <slot name="create"><code>CreateSkiaTexture</code></slot>
        <slot name="skiaTexture"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture"><code>SkiaTexture</code></a></slot>
        <slot name="msaa"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTextureDesc.IsMultisamplingEnabled"><code>IsMultisamplingEnabled</code></a></slot>
        <slot name="render"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture.Render(System.Action{SkiaSharp.SKCanvas})"><code>Render</code></a></slot>
        <slot name="skCanvas"><code>SKCanvas</code></slot>
    </resource>
</p>

```csharp
using SkiaSharp;
using Zenith.NET;
using Zenith.NET.Extensions.Skia;

context.InitializeSkia();

SkiaTexture canvasTexture = context.CreateSkiaTexture(new()
{
    Format = PixelFormat.B8G8R8A8UNorm,
    Width = width,
    Height = height,
    IsMultisamplingEnabled = true
});

canvasTexture.Render(static canvas =>
{
    canvas.Clear(new SKColor(16, 22, 34));

    using SKPaint paint = new()
    {
        Color = new SKColor(56, 189, 248),
        IsAntialias = true
    };

    canvas.DrawCircle(240.0f, 180.0f, 96.0f, paint);
});
```

<h2 id="compositing-and-layout">
    <resource key="guides.extensions.skia.interop.title"></resource>
</h2>
<p>
    <resource key="guides.extensions.skia.interop.body">
        <slot name="skiaTexture"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture"><code>SkiaTexture</code></a></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="requiredLayout"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture.RequiredLayout"><code>RequiredLayout</code></a></slot>
        <slot name="render"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture.Render(System.Action{SkiaSharp.SKCanvas})"><code>Render</code></a></slot>
        <slot name="resolveDst"><a class="xref" href="xref:Zenith.NET.TextureLayout.ResolveDst"><code>TextureLayout.ResolveDst</code></a></slot>
        <slot name="colorAttachment"><a class="xref" href="xref:Zenith.NET.TextureLayout.ColorAttachment"><code>TextureLayout.ColorAttachment</code></a></slot>
    </resource>
</p>

```csharp
commandBuffer.Transition(canvasTexture, default, canvasTexture.RequiredLayout, TextureLayout.CopySrc);
commandBuffer.Transition(drawable, default, TextureLayout.ColorAttachment, TextureLayout.CopyDst);

commandBuffer.CopyTexture(canvasTexture, default, default, drawable, default, default, new()
{
    Width = canvasTexture.Desc.Width,
    Height = canvasTexture.Desc.Height,
    Depth = 1
});

commandBuffer.Transition(drawable, default, TextureLayout.CopyDst, TextureLayout.ColorAttachment);
commandBuffer.Transition(canvasTexture, default, TextureLayout.CopySrc, canvasTexture.RequiredLayout);
```
