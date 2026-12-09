# Experiments

While [ZenithTutorials](https://github.com/qian-o/ZenithTutorials) introduces RHI features one concept at a time, **Experiments** puts multi-pass rendering, offline Slang shader archives, and extension interop together into complete desktop applications.

Both apps automatically select **DirectX 12** on Windows, **Metal 4** on macOS, and **Vulkan 1.4** on Linux.

---

## [`CornellBox`](CornellBox) — Hybrid Raster & Inline `RayQuery` Sandbox

An interactive lighting and upscaling testbed combining G-Buffer rasterization with inline `RayQuery` global illumination, shadows, and reflections, driven by a live Dear ImGui inspector and presented through `FrameGenerationSwapChain`.

```mermaid
flowchart LR
    Sky["SkyPass"] --> GI["GIProbePass"]
    GBuf["GBufferPass"] --> GI
    GBuf --> Shd["ShadowPass"]
    Sky --> Refl["ReflectionPass"]
    GBuf --> Refl
    GI --> Refl
    Shd --> Refl
    Refl --> Light["LightingPass"]
    Light --> Up["UpscalingPass (DLSS / FSR / MetalFX)"]
    Up --> Out["OutputPass + ImGui + FrameGen"]
```

- **Packages exercised** — `Zenith.NET.Extensions.ImGui` · `Zenith.NET.Extensions.Upscaling` *(requires a ray-tracing-capable GPU)*.
- **Controls** — Hold **Right Mouse** to look around · `W` `A` `S` `D` `Q` `E` to fly (`Shift` to boost) · Use the ImGui panel to switch atmosphere presets, upscaling quality, and frame generation.

```sh
dotnet run --project sources/Experiments/CornellBox -c Release
```

---

## [`InkCanvas`](InkCanvas) — GPU-Accelerated 2D Vector Studio

A responsive vector sketching workspace built on `Zenith.NET.Extensions.Skia`. Draws stabilized freehand strokes, geometric shapes, selection handles, and live telemetry onto a multisampled `SkiaTexture`, then transitions and copies into the native `SwapChain`.

```mermaid
flowchart LR
    Canvas["CanvasPass + OverlayPass (SKCanvas)"] --> SkiaTex["SkiaTexture (MSAA)"]
    SkiaTex -->|"Transition (RequiredLayout -> CopySrc)"| Copy["CopyTexture"]
    Copy --> Drawable["SwapChain.Drawable -> Present()"]
```

- **Packages exercised** — `Zenith.NET.Extensions.Skia` *(demonstrates `SkiaTexture.RequiredLayout` interop across DX12, Metal 4, and Vulkan 1.4)*.
- **Controls** — **Left Mouse** draw / transform selection · **Right / Middle Mouse** or `Space` + drag to pan · **Scroll** or `Ctrl`/`⌘` + `+` `-` `0` to zoom · `Ctrl`/`⌘` + `Z` `Y` undo/redo · `Ctrl`/`⌘` + `D` duplicate · `Ctrl`/`⌘` + `S` export PNG.

```sh
dotnet run --project sources/Experiments/InkCanvas -c Release
```

---

## Offline Shader Compilation

`CornellBox` ships precompiled Slang bytecode in `Shaders/shaders.blob` alongside generated C# loaders (`Passes/*.g.cs`) defined by [`CornellBox/Shaders/shaders.json`](CornellBox/Shaders/shaders.json). After editing any `.slang` shader, recompile from the repository root via [`CompileShaders.cs`](../../CompileShaders.cs):

```sh
dotnet run CompileShaders.cs -- CornellBox
```
