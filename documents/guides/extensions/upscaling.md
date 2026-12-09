---
title: '@extUpscaling.title'
description: '@extUpscaling.description'
---

<h1 id="upscaling">
    <resource key="extUpscaling.title"></resource>
</h1>
<p>
    <resource key="extUpscaling.description"></resource>
</p>

```mermaid
flowchart LR
    API["Zenith.NET.Extensions.Upscaling"] --> DLSS["NVIDIA DLSS (DirectX 12 / Vulkan)"]
    API --> FSR["AMD FSR (DirectX 12 / Vulkan)"]
    API --> MetalFX["Apple MetalFX (Metal 4)"]
```

<h2 id="setup-and-capabilities">
    <resource key="extUpscaling.setup.title"></resource>
</h2>
<p>
    <resource key="extUpscaling.setup.body">
        <slot name="package"><code>Zenith.NET.Extensions.Upscaling</code></slot>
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

bool canSuperRes = context.Capabilities.SuperResolutionSupported;
bool canRayRecon = context.Capabilities.RayReconstructionSupported;
bool canFrameGen = context.Capabilities.FrameGenerationSupported;

// Add TextureUsages.UpscalingInput to every G-Buffer input texture passed into upscaling.
TextureDesc colorDesc = TextureDesc.ColorAttachment(PixelFormat.R16G16B16A16Float, renderWidth, renderHeight, 1, SampleCount.Count1);
colorDesc.Usages |= TextureUsages.UpscalingInput;
Texture colorTexture = context.CreateTexture(colorDesc);
```

<h2 id="super-resolution">
    <resource key="extUpscaling.superResolution.title"></resource>
</h2>
<p>
    <resource key="extUpscaling.superResolution.body">
        <slot name="superResolution"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.SuperResolution"><code>SuperResolution</code></a></slot>
        <slot name="preset"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.SuperResolutionDesc"><code>SuperResolutionDesc</code></a></slot>
        <slot name="helper"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.UpscalingHelper"><code>UpscalingHelper</code></a></slot>
    </resource>
</p>

```csharp
SuperResolutionDesc desc = SuperResolutionDesc.Preset(PixelFormat.R16G16B16A16Float, outputWidth, outputHeight, UpscalingQuality.Quality);
using SuperResolution superResolution = context.CreateSuperResolution(desc);

// Render your scene at desc.RenderWidth x desc.RenderHeight with jittered projection.
Vector2 jitterOffset = UpscalingHelper.JitterOffset(frameIndex, superResolution.Desc);
Matrix4x4 jitteredProjection = UpscalingHelper.JitterProjection(projection, jitterOffset, superResolution.Desc);

// After transitioning color, depth, and motionVectors to TextureLayout.Sampled, dispatch upscaling.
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

// Read the upscaled image from superResolution.Output (ready in TextureLayout.Sampled).
```

<h2 id="ray-reconstruction">
    <resource key="extUpscaling.rayReconstruction.title"></resource>
</h2>
<p>
    <resource key="extUpscaling.rayReconstruction.body">
        <slot name="rayReconstruction"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstruction"><code>RayReconstruction</code></a></slot>
        <slot name="args"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.RayReconstructionArgs"><code>RayReconstructionArgs</code></a></slot>
    </resource>
</p>

```csharp
RayReconstructionDesc rrDesc = RayReconstructionDesc.Preset(PixelFormat.R16G16B16A16Float, outputWidth, outputHeight, UpscalingQuality.Quality);
using RayReconstruction rayReconstruction = context.CreateRayReconstruction(rrDesc);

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
```

<h2 id="frame-generation">
    <resource key="extUpscaling.frameGeneration.title"></resource>
</h2>
<p>
    <resource key="extUpscaling.frameGeneration.body">
        <slot name="swapChain"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChain"><code>FrameGenerationSwapChain</code></a></slot>
        <slot name="args"><a class="xref" href="xref:Zenith.NET.Extensions.Upscaling.FrameGenerationSwapChainArgs"><code>FrameGenerationSwapChainArgs</code></a></slot>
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

// After rendering the frame, transition swapChain.Drawable to TextureLayout.Sampled before presentation.
commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Sampled);
commandBuffer.Submit();

if (enableFrameGeneration)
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
    });
}
else
{
    swapChain.Present();
}
```

<p>
    <resource key="extUpscaling.sampleLink">
        <slot name="sr"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/SuperResolutionRenderer.cs"><code>SuperResolutionRenderer.cs</code></a></slot>
        <slot name="rr"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/RayReconstructionRenderer.cs"><code>RayReconstructionRenderer.cs</code></a></slot>
        <slot name="fg"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/FrameGenerationRenderer.cs"><code>FrameGenerationRenderer.cs</code></a></slot>
    </resource>
</p>
