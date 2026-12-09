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

Zenith.NET exposes an explicit, bindless C# API over DirectX 12, Metal 4, and Vulkan 1.4, paired with Slang shader compilation, rendering extensions, and hosted UI controls.

- **Bindless resource model**: Buffers, textures, views, samplers, and acceleration structures expose 64-bit handles passed through constant buffers to `DescriptorHandle<T>` in Slang.
- **Explicit multi-queue execution**: Record work across graphics, compute, transfer, and presentation queues with explicit residency, layout transitions, timeline synchronization, ray queries, and mesh shading.
- **Runtime or offline Slang**: Compile Slang shaders at runtime with `Zenith.NET.Compiler` or load precompiled DXIL, MetalLib, and SPIR-V bytecode.
- **Direct or hosted presentation**: Present directly to native window surfaces or embed GPU viewports inside Avalonia, MAUI, Uno Platform, WinForms, WinUI 3, and WPF.

## Quick Start

Install a backend package (`Zenith.NET` is included transitively) and `Zenith.NET.Compiler` for runtime Slang compilation:

```sh
dotnet add package Zenith.NET.DirectX12
dotnet add package Zenith.NET.Compiler
```

Slang shader indexing bindless resources through `DescriptorHandle<T>`:

```slang
struct DrawConstants
{
    float4x4 WorldViewProjection;

    DescriptorHandle<Texture2D<float4>> Albedo;

    DescriptorHandle<SamplerState> LinearSampler;
};

ConstantBuffer<DrawConstants> draw;

[shader("fragment")]
float4 MainFS(float2 uv : TEXCOORD0) : SV_TARGET
{
    return draw.Albedo.Sample(draw.LinearSampler, uv);
}
```

C# host uploading resource handles, recording a render pass, and presenting:

```csharp
using GraphicsContext context = GraphicsContext.CreateDirectX12(useValidationLayer: true);

DrawConstants constants = new()
{
    WorldViewProjection = world * view * projection,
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
| [Zenith.NET](https://www.nuget.org/packages/Zenith.NET) | Core RHI abstractions, bindless handles, queues, pipelines, and synchronization. |
| [Zenith.NET.Compiler](https://www.nuget.org/packages/Zenith.NET.Compiler) | Slang shader compilation to DXIL, MetalLib, and SPIR-V. |
| [Zenith.NET.DirectX12](https://www.nuget.org/packages/Zenith.NET.DirectX12) | DirectX 12 backend for Windows. |
| [Zenith.NET.Metal](https://www.nuget.org/packages/Zenith.NET.Metal) | Metal 4 backend for macOS, iOS, and Mac Catalyst. |
| [Zenith.NET.Vulkan](https://www.nuget.org/packages/Zenith.NET.Vulkan) | Vulkan 1.4 backend for Windows, Linux, and Android. |
| [Zenith.NET.Extensions.ImageSharp](https://www.nuget.org/packages/Zenith.NET.Extensions.ImageSharp) | Image decoding, texture loading, and mipmap generation via ImageSharp. |
| [Zenith.NET.Extensions.ImGui](https://www.nuget.org/packages/Zenith.NET.Extensions.ImGui) | Dear ImGui renderer and input integration. |
| [Zenith.NET.Extensions.Skia](https://www.nuget.org/packages/Zenith.NET.Extensions.Skia) | GPU-accelerated 2D vector drawing via SkiaSharp. |
| [Zenith.NET.Extensions.Upscaling](https://www.nuget.org/packages/Zenith.NET.Extensions.Upscaling) | DLSS, FSR, and MetalFX super resolution, ray reconstruction, and frame generation. |
| [Zenith.NET.Views](https://www.nuget.org/packages/Zenith.NET.Views) | Shared viewport contract and frame pacing for hosted UI controls. |
| [Zenith.NET.Views.Avalonia](https://www.nuget.org/packages/Zenith.NET.Views.Avalonia) | Hosted rendering control for Avalonia. |
| [Zenith.NET.Views.Maui](https://www.nuget.org/packages/Zenith.NET.Views.Maui) | Hosted rendering control for .NET MAUI. |
| [Zenith.NET.Views.WinForms](https://www.nuget.org/packages/Zenith.NET.Views.WinForms) | Hosted rendering control for Windows Forms. |
| [Zenith.NET.Views.WinUI](https://www.nuget.org/packages/Zenith.NET.Views.WinUI) | Hosted rendering control for WinUI 3 and Uno Platform. |
| [Zenith.NET.Views.WPF](https://www.nuget.org/packages/Zenith.NET.Views.WPF) | Hosted rendering control for WPF. |

## Platform Requirements

| Backend | Platforms | Minimum Requirement |
| --- | --- | --- |
| DirectX 12 | Windows (x64, ARM64) | Windows 10/11, DirectX 12 Agility SDK, Shader Model 6.6 |
| Metal 4 | macOS, iOS, Mac Catalyst | macOS 26+ or iOS 26+ on Apple Silicon |
| Vulkan 1.4 | Windows, Linux (Wayland, X11), Android | Vulkan 1.4 driver |

## License

Released under the [MIT License](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE).
