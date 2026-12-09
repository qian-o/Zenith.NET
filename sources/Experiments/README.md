# Experiments

Standalone applications for testing rendering techniques and extension integrations on Zenith.NET. For step-by-step tutorials, see [Samples](https://qian-o.github.io/Zenith.NET/samples/index.html).

## Projects

| Project | Description |
| --- | --- |
| [CornellBox](CornellBox) | Interactive Cornell Box scene combining G-Buffer rasterization, `RayQuery` lighting and reflections, ImGui controls, and upscaling. Requires a ray-tracing-capable GPU. |
| [InkCanvas](InkCanvas) | Interactive 2D vector drawing canvas built on `Zenith.NET.Extensions.Skia`. |

## Running

```sh
dotnet run --project sources/Experiments/CornellBox -c Release
dotnet run --project sources/Experiments/InkCanvas -c Release
```
