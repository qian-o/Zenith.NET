# Zenith.NET

[![NuGet](https://img.shields.io/nuget/v/Zenith.NET?label=nuget)](https://www.nuget.org/packages/Zenith.NET)
[![Preview](https://img.shields.io/nuget/vpre/Zenith.NET?label=preview)](https://www.nuget.org/packages/Zenith.NET?prerelease=true)
[![CI](https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml/badge.svg?branch=master)](https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml)
[![License](https://img.shields.io/badge/license-MIT-blue)](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE)

Cross-platform low-level graphics and compute RHI for .NET across **DirectX 12**, **Metal 4**, and **Vulkan 1.4**.

[Documentation](https://qian-o.github.io/Zenith.NET/) · [Quickstart](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html) · [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html) · [API Reference](https://qian-o.github.io/Zenith.NET/api/) · [Discussions](https://github.com/qian-o/Zenith.NET/discussions)

## Overview

- **Explicit RHI** — Multi-queue command recording, explicit memory residency, stage barriers, texture layout transitions, and queue timelines across graphics, compute, indirect drawing, `RayQuery` ray tracing, and mesh shading.
- **Bindless Slang** — 64-bit `ResourceHandle` descriptors passed directly via constant buffers, with runtime or offline Slang compilation to DXIL, MetalLib, and SPIR-V.
- **Extensions** — ImageSharp texture loading, Dear ImGui overlays, GPU-accelerated Skia 2D canvas, and unified DLSS, FSR, and MetalFX upscaling and frame generation.
- **UI Views** — Shared `IZenithView` viewport controls for Avalonia, MAUI, Uno Platform, WinForms, WinUI 3, and WPF alongside native OS swap chains.

## Quick Start

Install the backend package for your target platform (`Zenith.NET` is included transitively) and the optional Slang compiler:

```sh
dotnet add package Zenith.NET.DirectX12   # Windows
dotnet add package Zenith.NET.Metal       # macOS / iOS / Mac Catalyst
dotnet add package Zenith.NET.Vulkan      # Windows / Linux / Android
dotnet add package Zenith.NET.Compiler    # Runtime Slang compiler
```

Create a `GraphicsContext`, record commands on a `CommandBuffer`, and present through a `SwapChain` (or embed inside a UI framework via `IZenithView`):

```csharp
using Zenith.NET;
using Zenith.NET.DirectX12;

using GraphicsContext context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
using SwapChain swapChain = context.CreateSwapChain(new()
{
    Surface = Surface.Win32(hwnd, width, height),
    Format = PixelFormat.B8G8R8A8UNorm,
    IsVerticalSyncEnabled = true
});

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(swapChain.Drawable, new(0.04f, 0.05f, 0.08f, 1.0f))], null);
// SetPipeline, SetVertexBuffer, SetConstantBuffer, Draw / Dispatch...
commandBuffer.EndRenderPass();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Present);
commandBuffer.Submit().Wait();

swapChain.Present();
```

See the [Quickstart Guide](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html) for a complete single-file cross-platform triangle, or explore runnable projects in [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html) and [ZenithTutorials](https://github.com/qian-o/ZenithTutorials).

## Packages

| Layer | NuGet Packages |
| --- | --- |
| **Core & Compiler** | [Zenith.NET](https://www.nuget.org/packages/Zenith.NET) · [Zenith.NET.Compiler](https://www.nuget.org/packages/Zenith.NET.Compiler) |
| **Backends** | [Zenith.NET.DirectX12](https://www.nuget.org/packages/Zenith.NET.DirectX12) · [Zenith.NET.Metal](https://www.nuget.org/packages/Zenith.NET.Metal) · [Zenith.NET.Vulkan](https://www.nuget.org/packages/Zenith.NET.Vulkan) |
| **Extensions** | [Zenith.NET.Extensions.ImageSharp](https://www.nuget.org/packages/Zenith.NET.Extensions.ImageSharp) · [Zenith.NET.Extensions.ImGui](https://www.nuget.org/packages/Zenith.NET.Extensions.ImGui) · [Zenith.NET.Extensions.Skia](https://www.nuget.org/packages/Zenith.NET.Extensions.Skia) · [Zenith.NET.Extensions.Upscaling](https://www.nuget.org/packages/Zenith.NET.Extensions.Upscaling) |
| **UI Views** | [Zenith.NET.Views](https://www.nuget.org/packages/Zenith.NET.Views) · [Zenith.NET.Views.Avalonia](https://www.nuget.org/packages/Zenith.NET.Views.Avalonia) · [Zenith.NET.Views.Maui](https://www.nuget.org/packages/Zenith.NET.Views.Maui) · [Zenith.NET.Views.WinForms](https://www.nuget.org/packages/Zenith.NET.Views.WinForms) · [Zenith.NET.Views.WinUI](https://www.nuget.org/packages/Zenith.NET.Views.WinUI) · [Zenith.NET.Views.WPF](https://www.nuget.org/packages/Zenith.NET.Views.WPF) |

## Platform Support

| Backend | Platforms | Minimum Requirement |
| --- | --- | --- |
| **DirectX 12** | Windows (`x64`, `ARM64`) | Windows 10/11, DirectX 12 Agility SDK, Shader Model 6.6+ |
| **Metal 4** | macOS, iOS, Mac Catalyst | macOS 26+ / iOS 26+ on Apple Silicon |
| **Vulkan 1.4** | Windows, Linux (Wayland / X11), Android | Vulkan 1.4 driver |

## License

Released under the [MIT License](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE).
