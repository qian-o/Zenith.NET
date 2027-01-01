---
title: '@guides.extensions.upscaling.title'
description: '@guides.extensions.upscaling.description'
---

<h1 id="upscaling"><resource key="guides.extensions.upscaling.title"></resource></h1>
<p><resource key="guides.extensions.upscaling.description"></resource></p>

```mermaid
flowchart LR
    API["Zenith.NET.Extensions.Upscaling"] -->|"DirectX 12 · Vulkan 1.4"| DLSS["NVIDIA DLSS"]
    API -->|"DirectX 12 · Vulkan 1.4"| FSR["AMD FSR"]
    API -->|"Metal 4"| MetalFX["Apple MetalFX"]
```

<h2 id="setup-and-capabilities"><resource key="guides.extensions.upscaling.setup.title"></resource></h2>
<p>
    <resource key="guides.extensions.upscaling.setup.body">
        <slot name="package"><a href="~/api/Zenith.NET.Extensions.Upscaling.yml"><code>Zenith.NET.Extensions.Upscaling</code></a></slot>
        <slot name="csproj"><code>.csproj</code></slot>
        <slot name="ngxRuntime"><code>NGXRuntime</code></slot>
        <slot name="fsrRuntime"><code>FSRRuntime</code></slot>
        <slot name="init"><code>InitializeUpscaling</code></slot>
        <slot name="upscalingInput"><code>TextureUsages.UpscalingInput</code></slot>
    </resource>
</p>

```xml
<ItemGroup>
    <NGXRuntime Include="All" />
    <FSRRuntime Include="All" />
</ItemGroup>
```

```csharp
using Zenith.NET;
using Zenith.NET.Extensions.Upscaling;

context.InitializeUpscaling();

bool superResolutionSupported = context.Capabilities.SuperResolutionSupported;
bool rayReconstructionSupported = context.Capabilities.RayReconstructionSupported;
bool frameGenerationSupported = context.Capabilities.FrameGenerationSupported;

TextureDesc colorDesc = TextureDesc.ColorAttachment(PixelFormat.R16G16B16A16Float, renderWidth, renderHeight, 1, SampleCount.Count1);
Texture colorTexture = context.CreateTexture(colorDesc with { Usages = colorDesc.Usages | TextureUsages.UpscalingInput });
```

<h2 id="super-resolution"><resource key="guides.extensions.upscaling.superResolution.title"></resource></h2>
<p>
    <resource key="guides.extensions.upscaling.superResolution.body">
        <slot name="superResolution"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.SuperResolution"><code>SuperResolution</code></a></slot>
        <slot name="preset"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.SuperResolutionDesc.Preset(Zenith.NET.PixelFormat,System.UInt32,System.UInt32,Zenith.NET.Extensions.Upscaling.UpscalingQuality)"><code>SuperResolutionDesc.Preset</code></a></slot>
        <slot name="helper"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.UpscalingHelper"><code>UpscalingHelper</code></a></slot>
        <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
        <slot name="output"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.SuperResolution.Output"><code>Output</code></a></slot>
    </resource>
</p>

```csharp
SuperResolutionDesc desc = SuperResolutionDesc.Preset(PixelFormat.R16G16B16A16Float, outputWidth, outputHeight, UpscalingQuality.Quality);
using SuperResolution superResolution = context.CreateSuperResolution(desc);

Vector2 jitterOffset = UpscalingHelper.JitterOffset(frameIndex, superResolution.Desc);
Matrix4x4 jitteredProjection = UpscalingHelper.JitterProjection(projection, jitterOffset, superResolution.Desc);

superResolution.Dispatch(commandBuffer, new()
{
    Color = colorTexture,
    Depth = depthTexture,
    MotionVectors = motionVectorsTexture,
    JitterOffset = jitterOffset,
    Projection = projection,
    DeltaTimeInSeconds = (float)deltaSeconds,
    Reset = frameIndex is 0
});

Texture upscaled = superResolution.Output;
```

<h2 id="ray-reconstruction"><resource key="guides.extensions.upscaling.rayReconstruction.title"></resource></h2>
<p>
    <resource key="guides.extensions.upscaling.rayReconstruction.body">
        <slot name="preset"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstructionDesc.Preset(Zenith.NET.PixelFormat,System.UInt32,System.UInt32,Zenith.NET.Extensions.Upscaling.UpscalingQuality)"><code>RayReconstructionDesc.Preset</code></a></slot>
        <slot name="rayReconstruction"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstruction"><code>RayReconstruction</code></a></slot>
        <slot name="helper"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.UpscalingHelper"><code>UpscalingHelper</code></a></slot>
        <slot name="args"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstructionArgs"><code>RayReconstructionArgs</code></a></slot>
        <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
        <slot name="output"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstruction.Output"><code>Output</code></a></slot>
    </resource>
</p>

```csharp
RayReconstructionDesc desc = RayReconstructionDesc.Preset(PixelFormat.R16G16B16A16Float, outputWidth, outputHeight, UpscalingQuality.Quality);
using RayReconstruction rayReconstruction = context.CreateRayReconstruction(desc);

Vector2 jitterOffset = UpscalingHelper.JitterOffset(frameIndex, rayReconstruction.Desc);
Matrix4x4 jitteredProjection = UpscalingHelper.JitterProjection(projection, jitterOffset, rayReconstruction.Desc);

rayReconstruction.Dispatch(commandBuffer, new()
{
    Color = noisyColorTexture,
    Depth = depthTexture,
    MotionVectors = motionVectorsTexture,
    DiffuseAlbedo = diffuseAlbedoTexture,
    SpecularAlbedo = specularAlbedoTexture,
    Normals = normalsTexture,
    Roughness = roughnessTexture,
    JitterOffset = jitterOffset,
    View = view,
    Projection = projection,
    DeltaTimeInSeconds = (float)deltaSeconds,
    Reset = frameIndex is 0
});

Texture upscaled = rayReconstruction.Output;
```

<h2 id="frame-generation"><resource key="guides.extensions.upscaling.frameGeneration.title"></resource></h2>
<p>
    <resource key="guides.extensions.upscaling.frameGeneration.body">
        <slot name="swapChain"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain"><code>FrameGenerationSwapChain</code></a></slot>
        <slot name="graphicsQueue"><a class="xref" href="xref:Zenith.NET.GraphicsContext.GraphicsQueue"><code>GraphicsQueue</code></a></slot>
        <slot name="drawable"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain.Drawable"><code>Drawable</code></a></slot>
        <slot name="sampled"><a class="xref" href="xref:Zenith.NET.TextureLayout.Sampled"><code>TextureLayout.Sampled</code></a></slot>
        <slot name="submission"><a class="xref" href="xref:Zenith.NET.Submission"><code>Submission</code></a></slot>
        <slot name="args"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChainArgs"><code>FrameGenerationSwapChainArgs</code></a></slot>
        <slot name="present"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain.Present*"><code>Present</code></a></slot>
        <slot name="resize"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain.Resize(System.UInt32,System.UInt32)"><code>Resize</code></a></slot>
        <slot name="frameGeneration"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGeneration"><code>FrameGeneration</code></a></slot>
    </resource>
</p>

```csharp
using FrameGenerationSwapChain swapChain = context.CreateFrameGenerationSwapChain(new()
{
    Surface = surface,
    Format = PixelFormat.B8G8R8A8UNorm,
    IsVerticalSyncEnabled = true
});

CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
commandBuffer.BeginRenderPass([ColorAttachment.Clear(swapChain.Drawable, clearColor)], null);
commandBuffer.EndRenderPass();
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Sampled);
Submission submission = commandBuffer.Submit();

if (isFrameGenerationEnabled)
{
    swapChain.Present(new FrameGenerationSwapChainArgs
    {
        Depth = depthTexture,
        MotionVectors = motionVectorsTexture,
        Hudless = sceneColorTexture,
        JitterOffset = Vector2.Zero,
        View = view,
        Projection = projection,
        DeltaTimeInSeconds = (float)deltaSeconds,
        Reset = reset
    }, submission);
}
else
{
    swapChain.Present(submission);
}
```
