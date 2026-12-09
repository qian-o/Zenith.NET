<p align="center">
  <img src="https://raw.githubusercontent.com/qian-o/Zenith.NET/master/documents/images/Zenith.NET.png" alt="Zenith.NET icon" width="128" height="128">
</p>

<h1 align="center">Zenith.NET</h1>

<p align="center">
  Cross-platform graphics and compute RHI for .NET
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/Zenith.NET"><img src="https://img.shields.io/nuget/v/Zenith.NET?label=stable" alt="NuGet stable version"></a>
  <a href="https://www.nuget.org/packages/Zenith.NET?prerelease=true"><img src="https://img.shields.io/nuget/vpre/Zenith.NET?label=prerelease" alt="NuGet prerelease version"></a>
  <a href="https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml"><img src="https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml/badge.svg?branch=master" alt="Continuous Integration status"></a>
</p>

<p align="center">
  <a href="https://qian-o.github.io/Zenith.NET/">Documentation</a> ·
  <a href="https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html">Quickstart</a> ·
  <a href="https://qian-o.github.io/Zenith.NET/samples/index.html">Samples</a> ·
  <a href="https://qian-o.github.io/Zenith.NET/api/">API Reference</a> ·
  <a href="https://www.nuget.org/packages/Zenith.NET">NuGet</a>
</p>

Zenith.NET is an explicit, bindless rendering hardware interface (RHI) for .NET across **DirectX 12**, **Metal 4**, and **Vulkan 1.4**.

## Features

- Explicit multi-queue command recording, memory residency, barriers, transitions, and timelines.
- Bindless resource indexing with Slang shaders compiled to DXIL, MetalLib, and SPIR-V.
- Graphics, compute, indirect drawing, inline `RayQuery` ray tracing, mesh shading, and queries.
- Native swap-chain presentation and GPU viewport controls for Avalonia, MAUI, Uno, WinForms, WinUI, and WPF.
- Optional extensions for ImageSharp textures, Dear ImGui, Skia 2D, and DLSS / FSR / MetalFX upscaling.

## Getting Started

Start with [Quickstart](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html) to render a cross-platform triangle in a single file, then read [Overview](https://qian-o.github.io/Zenith.NET/guides/getting-started/overview.html) and [Core RHI](https://qian-o.github.io/Zenith.NET/guides/core/context-and-queues.html), or explore runnable [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html).

## Packages

### Core & Backends

| Package | Description |
| --- | --- |
| [Zenith.NET](https://www.nuget.org/packages/Zenith.NET) | Core RHI abstractions, resources, pipelines, synchronization, and swap chains. |
| [Zenith.NET.Compiler](https://www.nuget.org/packages/Zenith.NET.Compiler) | Runtime and offline Slang shader compiler targeting DXIL, MetalLib, and SPIR-V. |
| [Zenith.NET.DirectX12](https://www.nuget.org/packages/Zenith.NET.DirectX12) | DirectX 12 backend for Windows. |
| [Zenith.NET.Metal](https://www.nuget.org/packages/Zenith.NET.Metal) | Metal 4 backend for macOS, iOS, and Mac Catalyst. |
| [Zenith.NET.Vulkan](https://www.nuget.org/packages/Zenith.NET.Vulkan) | Vulkan 1.4 backend for Windows, Linux, and Android. |

### Extensions

| Package | Description |
| --- | --- |
| [Zenith.NET.Extensions.ImageSharp](https://www.nuget.org/packages/Zenith.NET.Extensions.ImageSharp) | Texture decoding and mipmap upload via SixLabors.ImageSharp. |
| [Zenith.NET.Extensions.ImGui](https://www.nuget.org/packages/Zenith.NET.Extensions.ImGui) | Dear ImGui rendering, input forwarding, and GPU texture bindings. |
| [Zenith.NET.Extensions.Skia](https://www.nuget.org/packages/Zenith.NET.Extensions.Skia) | GPU-accelerated SkiaSharp 2D vector canvas and texture interop. |
| [Zenith.NET.Extensions.Upscaling](https://www.nuget.org/packages/Zenith.NET.Extensions.Upscaling) | Super Resolution, Ray Reconstruction, and Frame Generation via DLSS, FSR, and MetalFX. |

### UI Views

| Package | Description |
| --- | --- |
| [Zenith.NET.Views](https://www.nuget.org/packages/Zenith.NET.Views) | Shared `IZenithView` contract and adaptive frame scheduler. |
| [Zenith.NET.Views.Avalonia](https://www.nuget.org/packages/Zenith.NET.Views.Avalonia) | Avalonia UI GPU rendering control. |
| [Zenith.NET.Views.Maui](https://www.nuget.org/packages/Zenith.NET.Views.Maui) | .NET MAUI GPU rendering control. |
| [Zenith.NET.Views.WinForms](https://www.nuget.org/packages/Zenith.NET.Views.WinForms) | Windows Forms GPU rendering control. |
| [Zenith.NET.Views.WinUI](https://www.nuget.org/packages/Zenith.NET.Views.WinUI) | WinUI 3 and Uno Platform GPU rendering control. |
| [Zenith.NET.Views.WPF](https://www.nuget.org/packages/Zenith.NET.Views.WPF) | WPF GPU rendering control. |

## Community & License

Ask questions in [GitHub Discussions](https://github.com/qian-o/Zenith.NET/discussions). Released under the [MIT License](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE).
