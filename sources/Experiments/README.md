# Experiments

Standalone desktop applications built on Zenith.NET, exercising multi-pass rendering, offline Slang shader archives, and extension interop across **DirectX 12** (Windows), **Metal 4** (macOS), and **Vulkan 1.4** (Linux).

---

## [`CornellBox`](CornellBox)

Interactive Cornell Box renderer combining G-Buffer rasterization with inline `RayQuery` global illumination, shadows, and reflections, paired with a Dear ImGui inspector and `FrameGenerationSwapChain`.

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

- **Extensions** — `Zenith.NET.Extensions.ImGui` · `Zenith.NET.Extensions.Upscaling` (requires a ray-tracing-capable GPU).
- **Controls** — Hold **Right Mouse** to look · `W` `A` `S` `D` `Q` `E` to move (`Shift` to accelerate) · ImGui panel for atmosphere presets, upscaling quality, and frame generation.

```sh
dotnet run --project sources/Experiments/CornellBox -c Release
```

---

## [`InkCanvas`](InkCanvas)

GPU-accelerated 2D vector drawing application built on `Zenith.NET.Extensions.Skia`. Renders stabilized strokes, geometric shapes, selection handles, and frame telemetry onto a multisampled `SkiaTexture`, then transitions and copies into the native `SwapChain`.

```mermaid
flowchart LR
    Canvas["CanvasPass + OverlayPass (SKCanvas)"] --> SkiaTex["SkiaTexture (MSAA)"]
    SkiaTex -->|"Transition (RequiredLayout -> CopySrc)"| Copy["CopyTexture"]
    Copy --> Drawable["SwapChain.Drawable -> Present()"]
```

- **Extensions** — `Zenith.NET.Extensions.Skia`.
- **Controls** — **Left Mouse** draw or transform selection · **Right / Middle Mouse** or `Space` + drag to pan · **Scroll** or `Ctrl`/`⌘` + `+` `-` `0` to zoom · `Ctrl`/`⌘` + `Z` `Y` undo/redo · `Ctrl`/`⌘` + `D` duplicate · `Ctrl`/`⌘` + `S` export PNG.

```sh
dotnet run --project sources/Experiments/InkCanvas -c Release
```

---

## Offline Shader Compilation

`CornellBox` embeds precompiled Slang bytecode in `Shaders/shaders.blob` with generated C# loaders (`Passes/*.g.cs`) configured by [`CornellBox/Shaders/shaders.json`](CornellBox/Shaders/shaders.json). After editing `.slang` files, recompile from the repository root via [`CompileShaders.cs`](../../CompileShaders.cs):

```sh
dotnet run CompileShaders.cs -- CornellBox
```
