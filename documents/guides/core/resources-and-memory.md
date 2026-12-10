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
        <slot name="heapDesc"><a class="xref" href="xref:Zenith.NET.HeapDesc"><code>HeapDesc</code></a></slot>
        <slot name="gpuOnly"><a class="xref" href="xref:Zenith.NET.MemoryResidency.GpuOnly"><code>GpuOnly</code></a></slot>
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

<h2 id="buffers">
    <resource key="coreResources.buffers.title"></resource>
</h2>
<p>
    <resource key="coreResources.buffers.body">
        <slot name="createBuffer"><a class="xref" href="xref:Zenith.NET.GraphicsContext.CreateBuffer(Zenith.NET.BufferDesc)"><code>CreateBuffer</code></a></slot>
        <slot name="bufferUsages"><a class="xref" href="xref:Zenith.NET.BufferUsages"><code>BufferUsages</code></a></slot>
        <slot name="bufferDesc"><a class="xref" href="xref:Zenith.NET.BufferDesc"><code>BufferDesc</code></a></slot>
        <slot name="transferDst"><a class="xref" href="xref:Zenith.NET.BufferUsages.TransferDst"><code>BufferUsages.TransferDst</code></a></slot>
        <slot name="transferSrc"><a class="xref" href="xref:Zenith.NET.BufferUsages.TransferSrc"><code>BufferUsages.TransferSrc</code></a></slot>
    </resource>
</p>
<p>
    <resource key="coreResources.buffers.syncTransfers">
        <slot name="bufferUpload"><a class="xref" href="xref:Zenith.NET.Buffer.Upload(System.UInt32,Zenith.NET.BufferData)"><code>Buffer.Upload</code></a></slot>
        <slot name="bufferDownload"><a class="xref" href="xref:Zenith.NET.Buffer.Download(System.UInt32,Zenith.NET.BufferData)"><code>Buffer.Download</code></a></slot>
        <slot name="cpuWriteOnly"><a class="xref" href="xref:Zenith.NET.MemoryResidency.CpuWriteOnly"><code>CpuWriteOnly</code></a></slot>
        <slot name="cpuReadOnly"><a class="xref" href="xref:Zenith.NET.MemoryResidency.CpuReadOnly"><code>CpuReadOnly</code></a></slot>
        <slot name="gpuOnly"><a class="xref" href="xref:Zenith.NET.MemoryResidency.GpuOnly"><code>GpuOnly</code></a></slot>
        <slot name="map"><a class="xref" href="xref:Zenith.NET.Buffer.Map"><code>Map</code></a></slot>
        <slot name="unmap"><a class="xref" href="xref:Zenith.NET.Buffer.Unmap"><code>Unmap</code></a></slot>
    </resource>
</p>
<p>
    <resource key="coreResources.buffers.batchedTransfers">
        <slot name="commandUpload"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Upload(Zenith.NET.Buffer,System.UInt32,Zenith.NET.BufferData)"><code>CommandBuffer.Upload</code></a></slot>
        <slot name="commandDownload"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Download(Zenith.NET.Buffer,System.UInt32,Zenith.NET.BufferData)"><code>CommandBuffer.Download</code></a></slot>
        <slot name="wait"><a class="xref" href="xref:Zenith.NET.TimelineValue.Wait"><code>Wait</code></a></slot>
    </resource>
</p>

```csharp
Buffer constantBuffer = context.CreateBuffer(new()
{
    SizeInBytes = (uint)sizeof(Vector4),
    Usages = BufferUsages.Constant,
    Residency = MemoryResidency.CpuWriteOnly
});

Vector4 tint = Vector4.One;
constantBuffer.Upload(0, new()
{
    Pointer = (nint)(&tint),
    SizeInBytes = (uint)sizeof(Vector4)
});

Buffer vertexBuffer = context.CreateBuffer(BufferDesc.Vertex(vertexDataSizeInBytes));
Buffer indexBuffer = context.CreateBuffer(BufferDesc.Index(indexDataSizeInBytes));

CommandBuffer commandBuffer = context.TransferQueue.CommandBuffer();
commandBuffer.Upload(vertexBuffer, 0, new()
{
    Pointer = vertexDataPointer,
    SizeInBytes = vertexDataSizeInBytes
});
commandBuffer.Upload(indexBuffer, 0, new()
{
    Pointer = indexDataPointer,
    SizeInBytes = indexDataSizeInBytes
});
commandBuffer.Submit().Wait();
```

<h2 id="textures">
    <resource key="coreResources.textures.title"></resource>
</h2>
<p>
    <resource key="coreResources.textures.body">
        <slot name="textureDesc"><a class="xref" href="xref:Zenith.NET.TextureDesc"><code>TextureDesc</code></a></slot>
        <slot name="textureUpload"><a class="xref" href="xref:Zenith.NET.Texture.Upload(Zenith.NET.TextureSubresource,Zenith.NET.TextureLayout,Zenith.NET.TextureLayout,Zenith.NET.Offset3D,Zenith.NET.Extent3D,Zenith.NET.TextureData)"><code>Texture.Upload</code></a></slot>
        <slot name="commandUpload"><a class="xref" href="xref:Zenith.NET.CommandBuffer.Upload(Zenith.NET.Texture,Zenith.NET.TextureSubresource,Zenith.NET.Offset3D,Zenith.NET.Extent3D,Zenith.NET.TextureData)"><code>CommandBuffer.Upload</code></a></slot>
        <slot name="transferDst"><a class="xref" href="xref:Zenith.NET.TextureUsages.TransferDst"><code>TextureUsages.TransferDst</code></a></slot>
        <slot name="copyDst"><a class="xref" href="xref:Zenith.NET.TextureLayout.CopyDst"><code>TextureLayout.CopyDst</code></a></slot>
        <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
        <slot name="imageSharp"><a href="~/guides/extensions/imagesharp.md"><code>Zenith.NET.Extensions.ImageSharp</code></a></slot>
    </resource>
</p>

```csharp
Texture albedo = context.CreateTexture(TextureDesc.Texture2D(PixelFormat.R8G8B8A8UNorm, width, height, 1, SampleCount.Count1));
Extent3D extent = new()
{
    Width = width,
    Height = height,
    Depth = 1
};
TextureData textureData = new()
{
    Pointer = pixelDataPointer,
    SizeInBytes = width * height * 4,
    RowStrideInBytes = width * 4,
    SliceStrideInBytes = width * height * 4
};
albedo.Upload(default, TextureLayout.Undefined, TextureLayout.Sampled, default, extent, textureData);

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
```

<h2 id="samplers">
    <resource key="coreResources.samplers.title"></resource>
</h2>
<p>
    <resource key="coreResources.samplers.body">
        <slot name="sampler"><a class="xref" href="xref:Zenith.NET.Sampler"><code>Sampler</code></a></slot>
        <slot name="samplerDesc"><a class="xref" href="xref:Zenith.NET.SamplerDesc"><code>SamplerDesc</code></a></slot>
    </resource>
</p>

```csharp
Sampler linearClamp = context.CreateSampler(SamplerDesc.LinearClamp());
Sampler anisotropic = context.CreateSampler(SamplerDesc.Anisotropic(16));
```

<h2 id="resource-views">
    <resource key="coreResources.views.title"></resource>
</h2>
<p>
    <resource key="coreResources.views.body">
        <slot name="bufferView"><a class="xref" href="xref:Zenith.NET.BufferView"><code>BufferView</code></a></slot>
        <slot name="textureView"><a class="xref" href="xref:Zenith.NET.TextureView"><code>TextureView</code></a></slot>
    </resource>
</p>

```csharp
BufferView storageView = context.CreateBufferView(BufferViewDesc.StorageReadOnly(storageBuffer, 0, sliceSizeInBytes, elementStrideInBytes));

TextureView mipView = context.CreateTextureView(new()
{
    Texture = texture,
    Type = TextureType.Texture2D,
    Format = texture.Desc.Format,
    Range = new()
    {
        BaseMipLevel = 1,
        LevelCount = 1,
        BaseArrayLayer = 0,
        LayerCount = 1
    }
});
```

<h2 id="heaps-and-lifetime">
    <resource key="coreResources.heaps.title"></resource>
</h2>
<p>
    <resource key="coreResources.heaps.body">
        <slot name="getSizeAndAlignment"><a class="xref" href="xref:Zenith.NET.GraphicsContext.GetSizeAndAlignment*"><code>GetSizeAndAlignment</code></a></slot>
        <slot name="heap"><a class="xref" href="xref:Zenith.NET.Heap"><code>Heap</code></a></slot>
        <slot name="createBuffer"><a class="xref" href="xref:Zenith.NET.Heap.CreateBuffer(System.UInt64,Zenith.NET.BufferDesc)"><code>CreateBuffer</code></a></slot>
        <slot name="createTexture"><a class="xref" href="xref:Zenith.NET.Heap.CreateTexture(System.UInt64,Zenith.NET.TextureDesc)"><code>CreateTexture</code></a></slot>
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

using Texture placedTexture = heap.CreateTexture(0, desc);
```

<aside class="geist-callout geist-callout-warn">
    <p>
        <resource key="coreResources.heaps.lifetime">
            <slot name="heap"><a class="xref" href="xref:Zenith.NET.Heap"><code>Heap</code></a></slot>
        </resource>
    </p>
</aside>
