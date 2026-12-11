---
title: '@guides.extensions.imageSharp.title'
description: '@guides.extensions.imageSharp.description'
---

<h1 id="imagesharp">
    <resource key="guides.extensions.imageSharp.title"></resource>
</h1>
<p>
    <resource key="guides.extensions.imageSharp.description"></resource>
</p>

<h2 id="loading-textures">
    <resource key="guides.extensions.imageSharp.loading.title"></resource>
</h2>
<p>
    <resource key="guides.extensions.imageSharp.loading.body">
        <slot name="package"><a href="~/api/Zenith.NET.Extensions.ImageSharp.yml"><code>Zenith.NET.Extensions.ImageSharp</code></a></slot>
        <slot name="graphicsContext"><a class="xref" href="xref:Zenith.NET.GraphicsContext"><code>GraphicsContext</code></a></slot>
        <slot name="loadFile"><code>LoadTextureFromFile</code></slot>
        <slot name="loadStream"><code>LoadTextureFromStream</code></slot>
    </resource>
</p>

```csharp
using Zenith.NET;
using Zenith.NET.Extensions.ImageSharp;

Texture albedo = context.LoadTextureFromFile("Assets/Textures/albedo.png", srgb: true, mipmaps: true);

using FileStream stream = File.OpenRead("Assets/Textures/normal.png");
Texture normalMap = context.LoadTextureFromStream(stream, srgb: false, mipmaps: false);
```

<h2 id="behavior-and-layout">
    <resource key="guides.extensions.imageSharp.parameters.title"></resource>
</h2>
<table>
    <thead>
        <tr>
            <th><resource key="guides.extensions.imageSharp.parameters.table.item"></resource></th>
            <th><resource key="guides.extensions.imageSharp.parameters.table.defaultValue"></resource></th>
            <th><resource key="guides.extensions.imageSharp.parameters.table.behavior"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><code>srgb</code></td>
            <td><code>true</code></td>
            <td>
                <resource key="guides.extensions.imageSharp.parameters.table.srgbBehavior">
                    <slot name="trueVal"><code>true</code></slot>
                    <slot name="falseVal"><code>false</code></slot>
                    <slot name="srgb"><a class="xref" href="xref:Zenith.NET.PixelFormat.R8G8B8A8SRgb"><code>R8G8B8A8SRgb</code></a></slot>
                    <slot name="unorm"><a class="xref" href="xref:Zenith.NET.PixelFormat.R8G8B8A8UNorm"><code>R8G8B8A8UNorm</code></a></slot>
                </resource>
            </td>
        </tr>
        <tr>
            <td><code>mipmaps</code></td>
            <td><code>true</code></td>
            <td>
                <resource key="guides.extensions.imageSharp.parameters.table.mipmapsBehavior">
                    <slot name="trueVal"><code>true</code></slot>
                    <slot name="falseVal"><code>false</code></slot>
                </resource>
            </td>
        </tr>
        <tr>
            <td><resource key="guides.extensions.imageSharp.parameters.table.outputItem"></resource></td>
            <td><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></td>
            <td>
                <resource key="guides.extensions.imageSharp.parameters.table.outputBehavior">
                    <slot name="sampledHandle"><a class="xref" href="xref:Zenith.NET.Texture.SampledHandle"><code>SampledHandle</code></a></slot>
                </resource>
            </td>
        </tr>
    </tbody>
</table>
