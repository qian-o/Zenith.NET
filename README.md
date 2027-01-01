<div align="center">

![Zenith.NET](https://raw.githubusercontent.com/qian-o/Zenith.NET/master/documents/images/Zenith.NET.png)

# Zenith.NET

Cross-platform graphics and compute RHI for .NET across DirectX 12, Metal 4, and Vulkan 1.4.

[![NuGet](https://img.shields.io/nuget/v/Zenith.NET?style=flat-square&label=nuget&color=0B79F7)](https://www.nuget.org/packages/Zenith.NET)
[![Preview](https://img.shields.io/nuget/vpre/Zenith.NET?style=flat-square&label=preview&color=2AB4F7)](https://www.nuget.org/packages/Zenith.NET?prerelease=true)
[![Build](https://img.shields.io/github/actions/workflow/status/qian-o/Zenith.NET/continuous-integration.yml?branch=master&style=flat-square&label=build)](https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml)
[![License](https://img.shields.io/badge/license-MIT-555555?style=flat-square)](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE)

[Documentation](https://qian-o.github.io/Zenith.NET/) · [Quickstart](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html) · [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html) · [API Reference](https://qian-o.github.io/Zenith.NET/api/) · [Discussions](https://github.com/qian-o/Zenith.NET/discussions)

</div>

## Overview

Zenith.NET exposes an explicit, bindless C# API over DirectX 12, Metal 4, and Vulkan 1.4, paired with Slang shader compilation, rendering extensions, and UI rendering controls.

- **Bindless resource model**: Buffers, textures, resource views, samplers, and acceleration structures expose 64-bit handles passed through constant buffers to `DescriptorHandle<T>` in Slang.
- **Explicit multi-queue execution**: Record work across graphics, compute, transfer, and presentation queues with explicit memory residency, layout transitions, cross-queue synchronization, ray queries, and mesh shading.
- **Slang shader pipeline**: Compile row-major Slang shaders at runtime with `Zenith.NET.Compiler` or load precompiled DXIL, MetalLib, and SPIR-V bytecode.
- **Direct or hosted presentation**: Present directly to native window surfaces or embed rendering controls inside Avalonia, MAUI, Uno Platform, WinForms, WinUI 3, and WPF.

## Quick Start

Install a graphics API implementation package and `Zenith.NET.Compiler` for runtime Slang compilation. Implementation packages include `Zenith.NET` automatically:

```sh
dotnet add package Zenith.NET.DirectX12
dotnet add package Zenith.NET.Compiler
```

Define bindless resources in Slang with `DescriptorHandle<T>`:

```slang
struct DrawConstants
{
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

Upload resource handles to a constant buffer, record a render pass, and present in C#:

```csharp
using GraphicsContext context = GraphicsContext.CreateDirectX12(useValidationLayer: true);

DrawConstants constants = new()
{
    Tint = Vector4.One,
    Albedo = albedoTexture.SampledHandle,
    LinearSampler = linearSampler.Handle
};

constantBuffer.Upload(0, new()
{
    Pointer = (nint)(&constants),
    SizeInBytes = (uint)sizeof(DrawConstants)
});

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();

commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(swapChain.Drawable, new(0.04f, 0.05f, 0.08f, 1.0f))], null);

commandBuffer.SetPipeline(pipeline);
commandBuffer.SetConstantBuffer(constantBuffer, 0);
commandBuffer.SetVertexBuffer(vertexBuffer, 0, 0);
commandBuffer.Draw(vertexCount, 1, 0, 0);

commandBuffer.EndRenderPass();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Present);
commandBuffer.Submit().Wait();

swapChain.Present();
```

## Packages

| Package | Description |
| --- | --- |
| [Zenith.NET](https://www.nuget.org/packages/Zenith.NET) | Shared RHI abstractions, resources, pipelines, queues, synchronization, and swap chains |
| [Zenith.NET.Compiler](https://www.nuget.org/packages/Zenith.NET.Compiler) | Slang shader compilation to DXIL, MetalLib, and SPIR-V |
| [Zenith.NET.DirectX12](https://www.nuget.org/packages/Zenith.NET.DirectX12) | DirectX 12 implementation for Windows |
| [Zenith.NET.Metal](https://www.nuget.org/packages/Zenith.NET.Metal) | Metal 4 implementation for macOS, iOS, and Mac Catalyst |
| [Zenith.NET.Vulkan](https://www.nuget.org/packages/Zenith.NET.Vulkan) | Vulkan 1.4 implementation for Windows, Linux, and Android |
| [Zenith.NET.Extensions.ImageSharp](https://www.nuget.org/packages/Zenith.NET.Extensions.ImageSharp) | Image decoding, texture loading, and mipmap generation |
| [Zenith.NET.Extensions.ImGui](https://www.nuget.org/packages/Zenith.NET.Extensions.ImGui) | Dear ImGui rendering and input integration |
| [Zenith.NET.Extensions.Skia](https://www.nuget.org/packages/Zenith.NET.Extensions.Skia) | SkiaSharp 2D vector drawing on GPU textures |
| [Zenith.NET.Extensions.Upscaling](https://www.nuget.org/packages/Zenith.NET.Extensions.Upscaling) | Super resolution, ray reconstruction, and frame generation via DLSS, FSR, and MetalFX |
| [Zenith.NET.Views](https://www.nuget.org/packages/Zenith.NET.Views) | Shared context initialization and texture presentation for UI rendering controls |
| [Zenith.NET.Views.Avalonia](https://www.nuget.org/packages/Zenith.NET.Views.Avalonia) | Rendering control for Avalonia |
| [Zenith.NET.Views.Maui](https://www.nuget.org/packages/Zenith.NET.Views.Maui) | Rendering control for MAUI |
| [Zenith.NET.Views.WinForms](https://www.nuget.org/packages/Zenith.NET.Views.WinForms) | Rendering control for WinForms |
| [Zenith.NET.Views.WinUI](https://www.nuget.org/packages/Zenith.NET.Views.WinUI) | Rendering control for WinUI 3 and Uno Platform |
| [Zenith.NET.Views.WPF](https://www.nuget.org/packages/Zenith.NET.Views.WPF) | Rendering control for WPF |

## Platform Requirements

| Graphics API | Platforms | Minimum Requirement |
| --- | --- | --- |
| DirectX 12 | Windows | Windows 10/11, Agility SDK, Shader Model 6.8 |
| Metal 4 | macOS, iOS, Mac Catalyst | macOS 26+ or iOS 26+ (Apple Silicon) |
| Vulkan 1.4 | Windows, Linux, Android | Vulkan 1.4 driver |

## License

Released under the [MIT License](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE).
