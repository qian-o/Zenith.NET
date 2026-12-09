# Experiments

Standalone desktop applications exercising end-to-end rendering pipelines, offline shader compilation, and extension integrations on Zenith.NET.

For step-by-step tutorials, see [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html) and [ZenithTutorials](https://github.com/qian-o/ZenithTutorials).

## Projects

| Project | Extensions | Overview |
| --- | --- | --- |
| [CornellBox](CornellBox) | `ImGui` · `Upscaling` | Hybrid G-Buffer and inline `RayQuery` renderer (GI probes, ray-traced shadows and reflections, sky/atmosphere, Dear ImGui inspector, and DLSS / FSR / MetalFX upscaling and frame generation). Requires a ray-tracing-capable GPU. |
| [InkCanvas](InkCanvas) | `Skia` | GPU-accelerated 2D vector canvas rendering stabilized strokes, shapes, selection transforms, and telemetry onto `SkiaTexture` targets with undo/redo, themes, and PNG export. |

## Running

Each application selects **DirectX 12** on Windows, **Metal 4** on macOS, and **Vulkan 1.4** on Linux:

```sh
dotnet run --project sources/Experiments/CornellBox -c Release
dotnet run --project sources/Experiments/InkCanvas -c Release
```

## Recompiling Shaders

`CornellBox` embeds offline-compiled Slang bytecode (`Shaders/shaders.blob` and generated `Passes/*.g.cs` loaders) configured by [`Shaders/shaders.json`](CornellBox/Shaders/shaders.json). After editing `.slang` files, regenerate them from the repository root with [`CompileShaders.cs`](../../CompileShaders.cs):

```sh
dotnet run CompileShaders.cs -- CornellBox
```
