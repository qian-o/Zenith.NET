---
title: '@extImageSharp.title'
description: '@extImageSharp.description'
---

<h1 id="imagesharp">
    <resource key="extImageSharp.title"></resource>
</h1>
<p>
    <resource key="extImageSharp.description"></resource>
</p>

<h2 id="loading-textures">
    <resource key="extImageSharp.usage.title"></resource>
</h2>
<p>
    <resource key="extImageSharp.usage.body">
        <slot name="package"><code>Zenith.NET.Extensions.ImageSharp</code></slot>
        <slot name="loadFile"><code>LoadTextureFromFile</code></slot>
        <slot name="loadStream"><code>LoadTextureFromStream</code></slot>
    </resource>
</p>

```csharp
using Zenith.NET;
using Zenith.NET.Extensions.ImageSharp;

// Load an sRGB albedo texture with a full mipmap chain.
Texture albedo = context.LoadTextureFromFile("Assets/Textures/albedo.png", srgb: true, mipmaps: true);

// Load a linear data texture (e.g., normal map or mask) from any Stream without mipmaps.
using Stream stream = File.OpenRead("Assets/Textures/normal.png");
Texture normalMap = context.LoadTextureFromStream(stream, srgb: false, mipmaps: false);
```

<h2 id="behavior-and-layout">
    <resource key="extImageSharp.details.title"></resource>
</h2>
<ul>
    <li>
        <resource key="extImageSharp.details.format">
            <slot name="srgb"><a class="xref" href="xref:Zenith.NET.PixelFormat.R8G8B8A8SRgb"><code>R8G8B8A8SRgb</code></a></slot>
            <slot name="srgbFalse"><code>srgb: false</code></slot>
            <slot name="unorm"><a class="xref" href="xref:Zenith.NET.PixelFormat.R8G8B8A8UNorm"><code>R8G8B8A8UNorm</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="extImageSharp.details.mipmaps">
            <slot name="mipmapsFalse"><code>mipmaps: false</code></slot>
        </resource>
    </li>
    <li>
        <resource key="extImageSharp.details.layout">
            <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
            <slot name="sampledHandle"><a class="xref" href="xref:Zenith.NET.Texture.SampledHandle"><code>SampledHandle</code></a></slot>
        </resource>
    </li>
</ul>

<p>
    <resource key="extImageSharp.details.sampleLink">
        <slot name="renderer"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/TexturedQuadRenderer.cs"><code>TexturedQuadRenderer.cs</code></a></slot>
    </resource>
</p>
