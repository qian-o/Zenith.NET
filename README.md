<div align="center">

![Zenith.NET](https://raw.githubusercontent.com/qian-o/Zenith.NET/master/documents/images/Zenith.NET.png)

# Zenith.NET

Cross-platform low-level graphics and compute RHI for .NET across **DirectX 12**, **Metal 4**, and **Vulkan 1.4**.

[![NuGet](https://img.shields.io/nuget/v/Zenith.NET?style=flat-square&label=nuget&color=0B79F7)](https://www.nuget.org/packages/Zenith.NET)
[![Preview](https://img.shields.io/nuget/vpre/Zenith.NET?style=flat-square&label=preview&color=2AB4F7)](https://www.nuget.org/packages/Zenith.NET?prerelease=true)
[![Build](https://img.shields.io/github/actions/workflow/status/qian-o/Zenith.NET/continuous-integration.yml?branch=master&style=flat-square&label=build)](https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml)
[![License](https://img.shields.io/badge/license-MIT-555555?style=flat-square)](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE)

[Documentation](https://qian-o.github.io/Zenith.NET/) · [Quickstart](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html) · [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html) · [API Reference](https://qian-o.github.io/Zenith.NET/api/) · [Discussions](https://github.com/qian-o/Zenith.NET/discussions)

</div>

---

## Architecture

Zenith.NET provides a unified, explicit, bindless C# API over modern graphics backends, with optional packages for Slang shader compilation, rendering extensions, and UI framework controls.

```mermaid
flowchart LR
    App["C# Application"] --> Views["Views (Avalonia · MAUI · Uno · WinForms · WinUI · WPF)"]
    App --> Ext["Extensions (ImageSharp · ImGui · Skia · Upscaling)"]
    App --> Core["Zenith.NET (Core RHI)"]
    Views --> Core
    Ext --> Core
    Slang["Slang Shaders"] --> Compiler["Zenith.NET.Compiler (DXIL · MetalLib · SPIR-V)"]
    Compiler --> Core
    Core --> DX12["DirectX 12"]
    Core --> Metal["Metal 4"]
    Core --> Vulkan["Vulkan 1.4"]
```

- **Bindless resource model** — Buffers, textures, views, samplers, and acceleration structures expose 64-bit `ResourceHandle` values that pass through constant buffers and map directly to `DescriptorHandle<T>` in Slang.
- **Explicit multi-queue execution** — Record work across graphics, compute, transfer, and presentation queues with explicit memory residency, stage barriers, texture layout transitions, queue timelines, inline `RayQuery` ray tracing, and mesh shading.
- **Direct or hosted presentation** — Present to native OS windows via `Surface` and `SwapChain`, or embed GPU viewports inside Avalonia, MAUI, Uno Platform, WinForms, WinUI 3, and WPF via `IZenithView`.

## Example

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

C# host uploading handles, recording a render pass, and presenting:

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

## Backends & Platforms

Reference the backend package(s) for your target platforms (`Zenith.NET` is included transitively) and `Zenith.NET.Compiler` when compiling Slang at runtime:

```sh
dotnet add package Zenith.NET.DirectX12
dotnet add package Zenith.NET.Compiler
```

| Backend | Package | Platforms | Minimum Requirement |
| --- | --- | --- | --- |
| **DirectX 12** | [`Zenith.NET.DirectX12`](https://www.nuget.org/packages/Zenith.NET.DirectX12) | Windows (`x64`, `ARM64`) | Windows 10/11 · Agility SDK · Shader Model 6.6+ |
| **Metal 4** | [`Zenith.NET.Metal`](https://www.nuget.org/packages/Zenith.NET.Metal) | macOS · iOS · Mac Catalyst | macOS 26+ / iOS 26+ (Apple Silicon) |
| **Vulkan 1.4** | [`Zenith.NET.Vulkan`](https://www.nuget.org/packages/Zenith.NET.Vulkan) | Windows · Linux (Wayland / X11) · Android | Vulkan 1.4 driver |

## Packages

- **Core & Shaders** — [`Zenith.NET`](https://www.nuget.org/packages/Zenith.NET) (core RHI abstractions) · [`Zenith.NET.Compiler`](https://www.nuget.org/packages/Zenith.NET.Compiler) (Slang to `DXIL` / `MetalLib` / `SPIR-V`)
- **Extensions** (`Zenith.NET.Extensions.*`) — [`ImageSharp`](https://www.nuget.org/packages/Zenith.NET.Extensions.ImageSharp) (texture decoding & mipmaps) · [`ImGui`](https://www.nuget.org/packages/Zenith.NET.Extensions.ImGui) (Dear ImGui integration) · [`Skia`](https://www.nuget.org/packages/Zenith.NET.Extensions.Skia) (GPU 2D vector canvas) · [`Upscaling`](https://www.nuget.org/packages/Zenith.NET.Extensions.Upscaling) (DLSS, FSR & MetalFX super resolution, ray reconstruction & frame generation)
- **UI Views** (`Zenith.NET.Views.*`) — [`Views`](https://www.nuget.org/packages/Zenith.NET.Views) (shared `IZenithView` & frame scheduler) · [`Avalonia`](https://www.nuget.org/packages/Zenith.NET.Views.Avalonia) · [`Maui`](https://www.nuget.org/packages/Zenith.NET.Views.Maui) · [`WinForms`](https://www.nuget.org/packages/Zenith.NET.Views.WinForms) · [`WinUI`](https://www.nuget.org/packages/Zenith.NET.Views.WinUI) (WinUI 3 & Uno Platform) · [`WPF`](https://www.nuget.org/packages/Zenith.NET.Views.WPF)

## License

Released under the [MIT License](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE).
