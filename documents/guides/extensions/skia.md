---
title: '@extSkia.title'
description: '@extSkia.description'
---

<h1 id="skia">
    <resource key="extSkia.title"></resource>
</h1>
<p>
    <resource key="extSkia.description"></resource>
</p>

<h2 id="setup-and-drawing">
    <resource key="extSkia.setup.title"></resource>
</h2>
<p>
    <resource key="extSkia.setup.body">
        <slot name="package"><a href="~/api/Zenith.NET.Extensions.Skia.yml"><code>Zenith.NET.Extensions.Skia</code></a></slot>
        <slot name="init"><code>InitializeSkia</code></slot>
        <slot name="create"><code>CreateSkiaTexture</code></slot>
        <slot name="skiaTexture"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture"><code>SkiaTexture</code></a></slot>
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
    <resource key="extSkia.layout.title"></resource>
</h2>
<p>
    <resource key="extSkia.layout.body">
        <slot name="skiaTexture"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture"><code>SkiaTexture</code></a></slot>
        <slot name="texture"><a class="xref" href="xref:Zenith.NET.Texture"><code>Texture</code></a></slot>
        <slot name="requiredLayout"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture.RequiredLayout"><code>RequiredLayout</code></a></slot>
        <slot name="render"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture.Render(System.Action{SkiaSharp.SKCanvas})"><code>Render</code></a></slot>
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

<aside class="geist-callout geist-callout-warn">
    <p>
        <resource key="extSkia.layout.warning">
            <slot name="requiredLayout"><a class="xref" href="xref:Zenith.NET.Extensions.Skia.SkiaTexture.RequiredLayout"><code>RequiredLayout</code></a></slot>
            <slot name="resolveDst"><a class="xref" href="xref:Zenith.NET.TextureLayout.ResolveDst"><code>TextureLayout.ResolveDst</code></a></slot>
            <slot name="colorAttachment"><a class="xref" href="xref:Zenith.NET.TextureLayout.ColorAttachment"><code>TextureLayout.ColorAttachment</code></a></slot>
        </resource>
    </p>
</aside>

<p>
    <resource key="extSkia.layout.sampleLink">
        <slot name="renderer"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/SkiaRenderer.cs"><code>SkiaRenderer.cs</code></a></slot>
        <slot name="inkCanvas"><a href="https://github.com/qian-o/Zenith.NET/tree/master/sources/Experiments/InkCanvas"><code>InkCanvas</code></a></slot>
    </resource>
</p>
