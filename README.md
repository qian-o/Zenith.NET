<div align="center">

![Zenith.NET](https://raw.githubusercontent.com/qian-o/Zenith.NET/master/documents/images/Zenith.NET.png)

# Zenith.NET

**Write GPU code once in C# and Slang. Run natively on DirectX 12, Metal 4, and Vulkan 1.4.**

[![NuGet](https://img.shields.io/nuget/v/Zenith.NET?style=flat-square&label=nuget&color=0B79F7)](https://www.nuget.org/packages/Zenith.NET)
[![Preview](https://img.shields.io/nuget/vpre/Zenith.NET?style=flat-square&label=preview&color=2AB4F7)](https://www.nuget.org/packages/Zenith.NET?prerelease=true)
[![Build](https://img.shields.io/github/actions/workflow/status/qian-o/Zenith.NET/continuous-integration.yml?branch=master&style=flat-square&label=build)](https://github.com/qian-o/Zenith.NET/actions/workflows/continuous-integration.yml)
[![License](https://img.shields.io/badge/license-MIT-555555?style=flat-square)](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE)

[Documentation](https://qian-o.github.io/Zenith.NET/) · [Quickstart](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html) · [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html) · [API Reference](https://qian-o.github.io/Zenith.NET/api/) · [Discussions](https://github.com/qian-o/Zenith.NET/discussions)

</div>

---

Zenith.NET is an explicit, bindless rendering hardware interface (RHI) for .NET. It exposes modern GPU queues, memory residency, synchronization, ray tracing, and mesh shading behind one clean C# API—without hiding the hardware underneath.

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

- **Bindless from day one** — Every buffer, texture, sampler, and acceleration structure exposes a 64-bit `ResourceHandle`. Drop handles straight into a C# constant struct and index them as `DescriptorHandle<T>` in Slang—no root signatures or descriptor-set plumbing.
- **Explicit where it counts** — Record work across graphics, compute, transfer, and presentation queues. Control memory residency, stage barriers, layout transitions, and queue timelines directly, with first-class inline `RayQuery` ray tracing and mesh shading.
- **Host anywhere** — Drive a raw OS `SwapChain` for engines and standalone windows, or drop a `<ZenithView />` control straight into Avalonia, MAUI, Uno Platform, WinForms, WinUI 3, or WPF.

## A Taste of the API

Write shaders once in **Slang** using bindless `DescriptorHandle<T>` descriptors—no slot annotations required:

```slang
struct DrawConstants
{
    float4x4 WorldViewProj;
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

Pass 64-bit handles directly from **C#**, record an explicit render pass, and present:

```csharp
using GraphicsContext context = GraphicsContext.CreateDirectX12(useValidationLayer: true);

DrawConstants constants = new()
{
    WorldViewProj = world * view * projection,
    Albedo = albedoTexture.SampledHandle,
    LinearSampler = linearSampler.Handle
};
constantBuffer.Upload(0, new() { Pointer = (nint)(&constants), SizeInBytes = (uint)sizeof(DrawConstants) });

CommandBuffer commands = context.GraphicsQueue.CommandBuffer();
commands.Transition(swapChain.Drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commands.BeginRenderPass([ColorAttachment.Clear(swapChain.Drawable, new(0.04f, 0.05f, 0.08f, 1.0f))], null);

commands.SetPipeline(pipeline);
commands.SetConstantBuffer(constantBuffer, 0);
commands.SetVertexBuffer(vertexBuffer, 0, 0);
commands.Draw(vertexCount, 1, 0, 0);

commands.EndRenderPass();
commands.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Present);
commands.Submit().Wait();

swapChain.Present();
```

## Backends & Platforms

Install the backend(s) you target (`Zenith.NET` is brought in automatically) plus `Zenith.NET.Compiler` if compiling Slang at runtime:

```sh
dotnet add package Zenith.NET.DirectX12   # or Zenith.NET.Metal / Zenith.NET.Vulkan
dotnet add package Zenith.NET.Compiler    # optional runtime Slang compiler
```

| Backend | Package | Platforms | Minimum Baseline |
| --- | --- | --- | --- |
| **DirectX 12** | [`Zenith.NET.DirectX12`](https://www.nuget.org/packages/Zenith.NET.DirectX12) | Windows (`x64`, `ARM64`) | Windows 10/11 · Agility SDK · Shader Model 6.6+ |
| **Metal 4** | [`Zenith.NET.Metal`](https://www.nuget.org/packages/Zenith.NET.Metal) | macOS · iOS · Mac Catalyst | macOS 26+ / iOS 26+ (Apple Silicon) |
| **Vulkan 1.4** | [`Zenith.NET.Vulkan`](https://www.nuget.org/packages/Zenith.NET.Vulkan) | Windows · Linux (Wayland / X11) · Android | Vulkan 1.4 driver |

## Modular Ecosystem

- **Core & Shaders** — [`Zenith.NET`](https://www.nuget.org/packages/Zenith.NET) (core RHI abstractions) · [`Zenith.NET.Compiler`](https://www.nuget.org/packages/Zenith.NET.Compiler) (Slang -> `DXIL` / `MetalLib` / `SPIR-V`)
- **Extensions** (`Zenith.NET.Extensions.*`) — [`ImageSharp`](https://www.nuget.org/packages/Zenith.NET.Extensions.ImageSharp) (image decoding & mipmaps) · [`ImGui`](https://www.nuget.org/packages/Zenith.NET.Extensions.ImGui) (Dear ImGui overlays) · [`Skia`](https://www.nuget.org/packages/Zenith.NET.Extensions.Skia) (GPU 2D vector canvas) · [`Upscaling`](https://www.nuget.org/packages/Zenith.NET.Extensions.Upscaling) (DLSS, FSR & MetalFX super resolution, ray reconstruction & frame generation)
- **UI Views** (`Zenith.NET.Views.*`) — [`Views`](https://www.nuget.org/packages/Zenith.NET.Views) (shared `IZenithView` & frame scheduler) · [`Avalonia`](https://www.nuget.org/packages/Zenith.NET.Views.Avalonia) · [`Maui`](https://www.nuget.org/packages/Zenith.NET.Views.Maui) · [`WinForms`](https://www.nuget.org/packages/Zenith.NET.Views.WinForms) · [`WinUI`](https://www.nuget.org/packages/Zenith.NET.Views.WinUI) *(WinUI 3 & Uno Platform)* · [`WPF`](https://www.nuget.org/packages/Zenith.NET.Views.WPF)

## Learn & Explore

- **[Quickstart](https://qian-o.github.io/Zenith.NET/guides/getting-started/quickstart.html)** — Build and run a single-file cross-platform triangle from scratch.
- **[ZenithTutorials](https://github.com/qian-o/ZenithTutorials) & [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html)** — 12 interactive tutorials covering compute, indirect drawing, ray tracing, mesh shading, ImGui, Skia, and upscaling.
- **[Experiments](https://github.com/qian-o/Zenith.NET/tree/master/sources/Experiments)** — Full desktop showcase apps (`CornellBox` hybrid ray tracer and `InkCanvas` 2D vector studio).

## License

Released under the [MIT License](https://github.com/qian-o/Zenith.NET/blob/master/LICENSE).
