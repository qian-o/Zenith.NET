---
title: '@coreShaders.title'
description: '@coreShaders.description'
---

<h1 id="shaders-and-bindless">
    <resource key="coreShaders.title"></resource>
</h1>
<p>
    <resource key="coreShaders.description"></resource>
</p>

<h2 id="compiling-slang">
    <resource key="coreShaders.compilation.title"></resource>
</h2>
<p>
    <resource key="coreShaders.compilation.runtime">
        <slot name="compilerPackage"><code>Zenith.NET.Compiler</code></slot>
        <slot name="zenithCompiler"><a class="xref" href="xref:Zenith.NET.ZenithCompiler"><code>ZenithCompiler</code></a></slot>
        <slot name="shaderDesc"><a class="xref" href="xref:Zenith.NET.ShaderDesc"><code>ShaderDesc</code></a></slot>
        <slot name="threadGroup"><a class="xref" href="xref:Zenith.NET.ShaderDesc.ThreadGroup"><code>ThreadGroup</code></a></slot>
    </resource>
</p>

```csharp
ShaderDesc vertexShaderDesc = ZenithCompiler.CompileFromFile(context.GraphicsApi, shaderPath, "MainVS");
ShaderDesc computeShaderDesc = ZenithCompiler.CompileFromFile(context.GraphicsApi, computePath, "MainCS", new() { ["USE_TONEMAP"] = "1" }, [searchPath]);

using Shader vertexShader = context.CreateShader(vertexShaderDesc);
```

<p>
    <resource key="coreShaders.compilation.precompiled">
        <slot name="compilerPackage"><code>Zenith.NET.Compiler</code></slot>
        <slot name="shaderDesc"><a class="xref" href="xref:Zenith.NET.ShaderDesc"><code>ShaderDesc</code></a></slot>
        <slot name="threadGroup"><a class="xref" href="xref:Zenith.NET.ShaderDesc.ThreadGroup"><code>ThreadGroup</code></a></slot>
        <slot name="createShader"><a class="xref" href="xref:Zenith.NET.GraphicsContext.CreateShader(Zenith.NET.ShaderDesc)"><code>CreateShader</code></a></slot>
    </resource>
</p>

```csharp
using Shader computeShader = context.CreateShader(new()
{
    Bytecode = precompiledBytecode,
    EntryPoint = "MainCS",
    ThreadGroup = new()
    {
        X = 8,
        Y = 8,
        Z = 1
    }
});
```

<h2 id="bindless-model">
    <resource key="coreShaders.bindless.title"></resource>
</h2>
<p>
    <resource key="coreShaders.bindless.body">
        <slot name="resourceHandle"><a class="xref" href="xref:Zenith.NET.ResourceHandle"><code>ResourceHandle</code></a></slot>
        <slot name="setConstantBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetConstantBuffer(Zenith.NET.Buffer,System.UInt32)"><code>SetConstantBuffer</code></a></slot>
        <slot name="descriptorHandle"><code>DescriptorHandle&lt;T&gt;</code></slot>
    </resource>
</p>
<p>
    <resource key="coreShaders.bindless.binding">
        <slot name="setPipeline"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetPipeline*"><code>SetPipeline</code></a></slot>
        <slot name="setConstantBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetConstantBuffer(Zenith.NET.Buffer,System.UInt32)"><code>SetConstantBuffer</code></a></slot>
    </resource>
</p>

```mermaid
flowchart LR
    Res["Buffer / Texture / View / Sampler"] -->|"64-bit ResourceHandle"| CB["Constant Buffer"]
    CB -->|"SetConstantBuffer"| Slang["Slang DescriptorHandle"]
```

# [C#](#tab/csharp)

```csharp
[StructLayout(LayoutKind.Explicit, Size = 96)]
file struct DrawConstants
{
    [FieldOffset(0)]
    public Matrix4x4 WorldViewProjection;

    [FieldOffset(64)]
    public Vector4 Tint;

    [FieldOffset(80)]
    public ResourceHandle Albedo;

    [FieldOffset(88)]
    public ResourceHandle LinearSampler;
}

DrawConstants constants = new()
{
    WorldViewProjection = worldViewProjection,
    Tint = Vector4.One,
    Albedo = albedoTexture.SampledHandle,
    LinearSampler = linearSampler.Handle
};

constantBuffer.Upload(0, new()
{
    Pointer = (nint)(&constants),
    SizeInBytes = (uint)sizeof(DrawConstants)
});

commandBuffer.SetPipeline(pipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
```

# [Slang](#tab/slang)

```slang
struct DrawConstants
{
    float4x4 WorldViewProjection;

    float4 Tint;

    DescriptorHandle<Texture2D<float4>> Albedo;

    DescriptorHandle<SamplerState> LinearSampler;
};

ConstantBuffer<DrawConstants> draw;

[shader("fragment")]
float4 MainFS(float2 uv : TEXCOORD0) : SV_TARGET
{
    return draw.Albedo.Sample(draw.LinearSampler, uv) * draw.Tint;
}
```

***

<h2 id="handle-mapping">
    <resource key="coreShaders.mapping.title"></resource>
</h2>
<p>
    <resource key="coreShaders.mapping.body">
        <slot name="bufferView"><a class="xref" href="xref:Zenith.NET.BufferView"><code>BufferView</code></a></slot>
        <slot name="textureView"><a class="xref" href="xref:Zenith.NET.TextureView"><code>TextureView</code></a></slot>
    </resource>
</p>
<table>
    <thead>
        <tr>
            <th><resource key="coreShaders.mapping.table.handle"></resource></th>
            <th><resource key="coreShaders.mapping.table.slangType"></resource></th>
            <th><resource key="coreShaders.mapping.table.access"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><code>texture.<a class="xref" href="xref:Zenith.NET.Texture.SampledHandle">SampledHandle</a></code></td>
            <td><code>DescriptorHandle&lt;Texture2D&lt;float4&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.sampledTexture"></resource></td>
        </tr>
        <tr>
            <td><code>texture.<a class="xref" href="xref:Zenith.NET.Texture.StorageHandle">StorageHandle</a></code></td>
            <td><code>DescriptorHandle&lt;RWTexture2D&lt;float4&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.storageTexture"></resource></td>
        </tr>
        <tr>
            <td><code>buffer.<a class="xref" href="xref:Zenith.NET.Buffer.ConstantHandle">ConstantHandle</a></code></td>
            <td><code>DescriptorHandle&lt;ConstantBuffer&lt;T&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.constantBuffer"></resource></td>
        </tr>
        <tr>
            <td><code>buffer.<a class="xref" href="xref:Zenith.NET.Buffer.StorageReadOnlyHandle">StorageReadOnlyHandle</a></code></td>
            <td><code>DescriptorHandle&lt;StructuredBuffer&lt;T&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.storageRo"></resource></td>
        </tr>
        <tr>
            <td><code>buffer.<a class="xref" href="xref:Zenith.NET.Buffer.StorageReadWriteHandle">StorageReadWriteHandle</a></code></td>
            <td><code>DescriptorHandle&lt;RWStructuredBuffer&lt;T&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.storageRw"></resource></td>
        </tr>
        <tr>
            <td><code>sampler.<a class="xref" href="xref:Zenith.NET.Sampler.Handle">Handle</a></code></td>
            <td><code>DescriptorHandle&lt;SamplerState&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.sampler"></resource></td>
        </tr>
        <tr>
            <td><code>tlas.<a class="xref" href="xref:Zenith.NET.TopLevelAccelerationStructure.Handle">Handle</a></code></td>
            <td><code>DescriptorHandle&lt;RaytracingAccelerationStructure&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.tlas"></resource></td>
        </tr>
    </tbody>
</table>

<h2 id="layout-and-matrices">
    <resource key="coreShaders.layout.title"></resource>
</h2>
<ul>
    <li>
        <resource key="coreShaders.layout.vertex">
            <slot name="inputLayout"><a class="xref" href="xref:Zenith.NET.InputLayout"><code>InputLayout</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="coreShaders.layout.constants">
            <slot name="resourceHandle"><a class="xref" href="xref:Zenith.NET.ResourceHandle"><code>ResourceHandle</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="coreShaders.layout.matrices">
            <slot name="zenithCompiler"><a class="xref" href="xref:Zenith.NET.ZenithCompiler"><code>ZenithCompiler</code></a></slot>
            <slot name="flag"><code>-matrix-layout-row-major</code></slot>
        </resource>
    </li>
</ul>
