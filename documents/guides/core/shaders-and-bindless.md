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
    <resource key="coreShaders.compilation.body">
        <slot name="zenithCompiler"><a class="xref" href="xref:Zenith.NET.ZenithCompiler"><code>ZenithCompiler</code></a></slot>
        <slot name="shaderDesc"><a class="xref" href="xref:Zenith.NET.ShaderDesc"><code>ShaderDesc</code></a></slot>
        <slot name="threadGroup"><a class="xref" href="xref:Zenith.NET.ShaderDesc.ThreadGroup"><code>ThreadGroup</code></a></slot>
    </resource>
</p>

```csharp
ShaderDesc vsDesc = ZenithCompiler.CompileFromFile(context.GraphicsApi, shaderPath, "MainVS");
ShaderDesc csDesc = ZenithCompiler.CompileFromFile(context.GraphicsApi, computePath, "MainCS",
                                                   preprocessorMacros: new() { ["USE_TONEMAP"] = "1" },
                                                   searchPaths: [shaderIncludeDir]);

using Shader vertexShader = context.CreateShader(vsDesc);
```

<p>
    <resource key="coreShaders.compilation.offline">
        <slot name="compileShaders"><a href="https://github.com/qian-o/Zenith.NET/blob/master/CompileShaders.cs"><code>CompileShaders.cs</code></a></slot>
    </resource>
</p>

<h2 id="bindless-model">
    <resource key="coreShaders.bindless.title"></resource>
</h2>
<p>
    <resource key="coreShaders.bindless.body">
        <slot name="resourceHandle"><a class="xref" href="xref:Zenith.NET.ResourceHandle"><code>ResourceHandle</code></a></slot>
        <slot name="setConstantBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetConstantBuffer(Zenith.NET.Buffer,System.UInt32)"><code>SetConstantBuffer</code></a></slot>
    </resource>
</p>

```mermaid
flowchart LR
    Res["Resource / View / Sampler / TLAS"] -->|"64-bit ResourceHandle"| CB["Constant Buffer"]
    CB -->|"SetConstantBuffer(cb, offset)"| Slang["Slang DescriptorHandle"]
```

# [C#](#tab/csharp)

```csharp
[StructLayout(LayoutKind.Explicit, Size = 160)]
file struct Constants
{
    [FieldOffset(0)]
    public Matrix4x4 Model;

    [FieldOffset(64)]
    public Matrix4x4 ViewProjection;

    [FieldOffset(128)]
    public Vector3 CameraPosition;

    [FieldOffset(144)]
    public ResourceHandle Texture;

    [FieldOffset(152)]
    public ResourceHandle Sampler;
}

Constants constants = new()
{
    Model = model,
    ViewProjection = view * projection,
    CameraPosition = cameraPosition,
    Texture = texture.SampledHandle,
    Sampler = sampler.Handle
};

constantBuffer.Upload(0, new() { Pointer = (nint)(&constants), SizeInBytes = (uint)sizeof(Constants) });

commandBuffer.SetPipeline(pipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
```

# [Slang](#tab/slang)

```slang
struct Constants
{
    float4x4 Model;

    float4x4 ViewProjection;

    private float4 CameraPositionAndPadding;

    DescriptorHandle<Texture2D<float4>> Texture;

    DescriptorHandle<SamplerState> Sampler;

    property float3 CameraPosition
    {
        get { return CameraPositionAndPadding.xyz; }
    }
};

ConstantBuffer<Constants> constants;

[shader("fragment")]
float4 MainFS(float2 uv : TEXCOORD0) : SV_TARGET
{
    return constants.Texture.Sample(constants.Sampler, uv);
}
```

***

<h2 id="handle-mapping">
    <resource key="coreShaders.mapping.title"></resource>
</h2>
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
            <td><code>texture.<a class="code-reference" href="xref:Zenith.NET.Texture.SampledHandle">SampledHandle</a></code></td>
            <td><code>DescriptorHandle&lt;Texture2D&lt;float4&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.sampledTexture"></resource></td>
        </tr>
        <tr>
            <td><code>texture.<a class="code-reference" href="xref:Zenith.NET.Texture.StorageHandle">StorageHandle</a></code></td>
            <td><code>DescriptorHandle&lt;RWTexture2D&lt;float4&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.storageTexture"></resource></td>
        </tr>
        <tr>
            <td><code>buffer.<a class="code-reference" href="xref:Zenith.NET.Buffer.ConstantHandle">ConstantHandle</a></code></td>
            <td><code>DescriptorHandle&lt;ConstantBuffer&lt;T&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.constantBuffer"></resource></td>
        </tr>
        <tr>
            <td><code>buffer.<a class="code-reference" href="xref:Zenith.NET.Buffer.StorageReadOnlyHandle">StorageReadOnlyHandle</a></code></td>
            <td><code>DescriptorHandle&lt;StructuredBuffer&lt;T&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.storageRo"></resource></td>
        </tr>
        <tr>
            <td><code>buffer.<a class="code-reference" href="xref:Zenith.NET.Buffer.StorageReadWriteHandle">StorageReadWriteHandle</a></code></td>
            <td><code>DescriptorHandle&lt;RWStructuredBuffer&lt;T&gt;&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.storageRw"></resource></td>
        </tr>
        <tr>
            <td><code>sampler.<a class="code-reference" href="xref:Zenith.NET.Sampler.Handle">Handle</a></code></td>
            <td><code>DescriptorHandle&lt;SamplerState&gt;</code></td>
            <td><resource key="coreShaders.mapping.table.sampler"></resource></td>
        </tr>
        <tr>
            <td><code>tlas.<a class="code-reference" href="xref:Zenith.NET.TopLevelAccelerationStructure.Handle">Handle</a></code></td>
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
            <slot name="matrix4x4"><code>Matrix4x4</code></slot>
            <slot name="mul"><code>mul(vector, matrix)</code></slot>
        </resource>
    </li>
</ul>

<aside class="geist-callout geist-callout-warn">
    <p>
        <resource key="coreShaders.layout.alignment">
            <slot name="setPipeline"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetPipeline*"><code>SetPipeline</code></a></slot>
            <slot name="setConstantBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer.SetConstantBuffer(Zenith.NET.Buffer,System.UInt32)"><code>SetConstantBuffer</code></a></slot>
        </resource>
    </p>
</aside>
