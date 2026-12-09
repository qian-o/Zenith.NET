# Experiments

Standalone desktop applications built on Zenith.NET across DirectX 12 (Windows), Metal 4 (macOS), and Vulkan 1.4 (Linux).

## [CornellBox](CornellBox)

Interactive Cornell Box renderer combining G-Buffer rasterization with inline ray-query global illumination, shadows, and reflections, paired with a Dear ImGui inspector and frame-generating swap chain.

- **Pipeline**: Sky, G-Buffer, GI probe, shadow, reflection, lighting, temporal upscaling (DLSS, FSR, MetalFX), and final output with ImGui overlay.
- **Packages**: `Zenith.NET.Extensions.ImGui`, `Zenith.NET.Extensions.Upscaling` (requires a ray-tracing-capable GPU).
- **Controls**: Hold right mouse button to look, WASD and QE to move (Shift to accelerate), and use the ImGui panel to adjust atmosphere presets, upscaling quality, and frame generation.

```sh
dotnet run --project sources/Experiments/CornellBox -c Release
```

## [InkCanvas](InkCanvas)

GPU-accelerated 2D vector drawing application rendering stabilized strokes, geometric shapes, selection handles, and live frame telemetry onto a multisampled Skia texture before copying into the native swap chain.

- **Pipeline**: Skia canvas and telemetry overlay passes rendered into a multisampled `SkiaTexture`, transitioned and copied to `SwapChain.Drawable` for presentation.
- **Packages**: `Zenith.NET.Extensions.Skia`.
- **Controls**: Left mouse button to draw or transform selections, right or middle mouse button (or Space + drag) to pan, scroll wheel to zoom, and standard Ctrl/Cmd shortcuts for undo, redo, duplicate, zoom, and PNG export.

```sh
dotnet run --project sources/Experiments/InkCanvas -c Release
```

## Offline Shader Compilation

CornellBox embeds precompiled Slang bytecode in `Shaders/shaders.blob` alongside generated C# loaders configured by [CornellBox/Shaders/shaders.json](CornellBox/Shaders/shaders.json). After editing `.slang` files, recompile from the repository root with [CompileShaders.cs](../../CompileShaders.cs):

```sh
dotnet run CompileShaders.cs -- CornellBox
```
