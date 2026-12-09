---
title: '@coreResources.title'
description: '@coreResources.description'
---

<h1 id="resources-and-memory">
    <resource key="coreResources.title"></resource>
</h1>
<p>
    <resource key="coreResources.description"></resource>
</p>

<h2 id="memory-residency">
    <resource key="coreResources.residency.title"></resource>
</h2>
<p>
    <resource key="coreResources.residency.body">
        <slot name="residency"><a class="xref" href="xref:Zenith.NET.MemoryResidency"><code>MemoryResidency</code></a></slot>
        <slot name="bufferDesc"><a class="xref" href="xref:Zenith.NET.BufferDesc"><code>BufferDesc</code></a></slot>
        <slot name="textureDesc"><a class="xref" href="xref:Zenith.NET.TextureDesc"><code>TextureDesc</code></a></slot>
    </resource>
</p>

<table>
    <thead>
        <tr>
            <th><resource key="coreResources.residency.table.residency"></resource></th>
            <th><resource key="coreResources.residency.table.cpuAccess"></resource></th>
            <th><resource key="coreResources.residency.table.pattern"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.MemoryResidency.GpuOnly"><code>GpuOnly</code></a></td>
            <td><resource key="coreResources.residency.table.gpuOnlyAccess"></resource></td>
            <td><resource key="coreResources.residency.table.gpuOnlyPattern"></resource></td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.MemoryResidency.CpuWriteOnly"><code>CpuWriteOnly</code></a></td>
            <td><resource key="coreResources.residency.table.cpuWriteAccess"></resource></td>
            <td><resource key="coreResources.residency.table.cpuWritePattern"></resource></td>
        </tr>
        <tr>
            <td><a class="xref" href="xref:Zenith.NET.MemoryResidency.CpuReadOnly"><code>CpuReadOnly</code></a></td>
            <td><resource key="coreResources.residency.table.cpuReadAccess"></resource></td>
            <td><resource key="coreResources.residency.table.cpuReadPattern"></resource></td>
        </tr>
    </tbody>
</table>

<h2 id="buffers-and-transfers">
    <resource key="coreResources.buffers.title"></resource>
</h2>
<p>
    <resource key="coreResources.buffers.body">
        <slot name="bufferUsages"><a class="xref" href="xref:Zenith.NET.BufferUsages"><code>BufferUsages</code></a></slot>
        <slot name="upload"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Upload*"><code>CommandBuffer.Upload</code></a></slot>
    </resource>
</p>

```csharp
// Stage static data into GpuOnly memory via the transfer queue.
static unsafe Buffer CreateStaticBuffer<T>(GraphicsContext context, ReadOnlySpan<T> data, BufferUsages usages) where T : unmanaged
{
    uint sizeInBytes = (uint)(sizeof(T) * data.Length);

    Buffer buffer = context.CreateBuffer(new()
    {
        SizeInBytes = sizeInBytes,
        StrideInBytes = (uint)sizeof(T),
        Usages = usages | BufferUsages.TransferDst,
        Residency = MemoryResidency.GpuOnly
    });

    CommandBuffer commandBuffer = context.TransferQueue.CommandBuffer();
    fixed (T* pointer = data)
    {
        commandBuffer.Upload(buffer, 0, new() { Pointer = (nint)pointer, SizeInBytes = sizeInBytes });
    }
    commandBuffer.Submit().Wait();

    return buffer;
}

// Write per-frame constants directly from CPU memory.
Buffer constantBuffer = context.CreateBuffer(new()
{
    SizeInBytes = (uint)sizeof(Constants),
    Usages = BufferUsages.Constant,
    Residency = MemoryResidency.CpuWriteOnly
});
```

<p>
    <resource key="coreResources.buffers.transferNote">
        <slot name="commandUpload"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Upload*"><code>CommandBuffer.Upload</code></a></slot>
        <slot name="commandDownload"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Download*"><code>CommandBuffer.Download</code></a></slot>
        <slot name="wait"><a class="xref" href="xref:Zenith.NET.TimelineValue.Wait"><code>Wait()</code></a></slot>
    </resource>
</p>

<h2 id="textures-and-samplers">
    <resource key="coreResources.textures.title"></resource>
</h2>
<p>
    <resource key="coreResources.textures.body">
        <slot name="textureDesc"><a class="xref" href="xref:Zenith.NET.TextureDesc"><code>TextureDesc</code></a></slot>
        <slot name="samplerDesc"><a class="xref" href="xref:Zenith.NET.SamplerDesc"><code>SamplerDesc</code></a></slot>
        <slot name="imageSharp"><a href="~/guides/extensions/imagesharp.md"><code>Zenith.NET.Extensions.ImageSharp</code></a></slot>
    </resource>
</p>

```csharp
Texture colorTarget = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R16G16B16A16Float, width, height, 1, SampleCount.Count1));
Texture depthTarget = context.CreateTexture(TextureDesc.DepthStencilAttachment(PixelFormat.D32Float, width, height, SampleCount.Count1));

Texture computeOutput = context.CreateTexture(new()
{
    Type = TextureType.Texture2D,
    Format = PixelFormat.B8G8R8A8UNorm,
    Width = width,
    Height = height,
    Depth = 1,
    MipLevels = 1,
    ArrayLayers = 1,
    SampleCount = SampleCount.Count1,
    Usages = TextureUsages.Sampled | TextureUsages.Storage
});

Sampler linearClamp = context.CreateSampler(SamplerDesc.LinearClamp());
```

<h2 id="views-and-heaps">
    <resource key="coreResources.viewsHeaps.title"></resource>
</h2>
<p>
    <resource key="coreResources.viewsHeaps.viewsBody">
        <slot name="bufferView"><a class="xref" href="xref:Zenith.NET.BufferView"><code>BufferView</code></a></slot>
        <slot name="textureView"><a class="xref" href="xref:Zenith.NET.TextureView"><code>TextureView</code></a></slot>
    </resource>
</p>

```csharp
TextureView mipView = context.CreateTextureView(new()
{
    Texture = texture,
    Type = TextureType.Texture2D,
    Format = texture.Desc.Format,
    SubresourceRange = new() { FirstMipLevel = 1, MipLevelCount = 1, FirstArrayLayer = 0, ArrayLayerCount = 1 }
});
```

<p>
    <resource key="coreResources.viewsHeaps.heapsBody">
        <slot name="heap"><a class="xref" href="xref:Zenith.NET.Heap"><code>Heap</code></a></slot>
        <slot name="getSizeAndAlignment"><a class="xref" href="xref:Zenith.NET.GraphicsContext.GetSizeAndAlignment*"><code>GetSizeAndAlignment</code></a></slot>
    </resource>
</p>

```csharp
TextureDesc desc = TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 1024, 1024, 1, SampleCount.Count1);
SizeAndAlignment requirements = context.GetSizeAndAlignment(desc);

using Heap heap = context.CreateHeap(new()
{
    SizeInBytes = requirements.SizeInBytes,
    Residency = MemoryResidency.GpuOnly
});

using Texture placedTexture = heap.CreateTexture(desc, 0);
```

<aside class="geist-callout geist-callout-warn">
    <p>
        <resource key="coreResources.viewsHeaps.lifetime">
            <slot name="resourceHandle"><a class="xref" href="xref:Zenith.NET.ResourceHandle"><code>ResourceHandle</code></a></slot>
            <slot name="heap"><a class="xref" href="xref:Zenith.NET.Heap"><code>Heap</code></a></slot>
        </resource>
    </p>
</aside>
