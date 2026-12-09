---
title: '@samples.title'
description: '@samples.description'
---

<div class="samples-page">
    <header class="samples-hero">
        <h1 id="samples"><resource key="samples.title"></resource></h1>
        <p class="page-intro"><resource key="samples.description"></resource></p>
        <div class="samples-toolbar">
            <div class="hero-install">
                <code><span class="hero-install-prompt">$</span> git clone https://github.com/qian-o/ZenithTutorials.git</code>
                <button aria-label="@ui.action.copy" class="hero-install-copy" data-copy-text="git clone https://github.com/qian-o/ZenithTutorials.git" data-resource-label="ui.action.copy" type="button">
                    <svg class="geist-icon icon-copy" width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="5.5" y="5.5" width="8" height="8" rx="1.5"/><path d="M3.5 10.5h-1a1 1 0 0 1-1-1v-7a1 1 0 0 1 1-1h7a1 1 0 0 1 1 1v1"/></svg>
                    <svg class="geist-icon icon-check" width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3.25 8.5 6.5 11.75 12.75 4.75"/></svg>
                </button>
            </div>
            <div class="samples-filters" role="group">
                <button class="filter-pill active" data-sample-filter="all" type="button" aria-pressed="true"><resource key="samples.filter.all"></resource><span>14</span></button>
                <button class="filter-pill" data-sample-filter="core" type="button" aria-pressed="false"><resource key="samples.filter.core"></resource><span>7</span></button>
                <button class="filter-pill" data-sample-filter="ext" type="button" aria-pressed="false"><resource key="samples.filter.extensions"></resource><span>5</span></button>
                <button class="filter-pill" data-sample-filter="exp" type="button" aria-pressed="false"><resource key="samples.filter.experiments"></resource><span>2</span></button>
            </div>
        </div>
    </header>
    <div class="geist-hairline-wrap">
        <div class="samples-grid" id="samples-grid">
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">01</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/getting-started/quickstart.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Hello Triangle</h2>
                <p><resource key="samples.core.helloTriangle"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/HelloTriangleRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/HelloTriangle.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">02</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/core/resources-and-memory.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Spinning Cube</h2>
                <p><resource key="samples.core.spinningCube"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/SpinningCubeRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/SpinningCube.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">03</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/core/shaders-and-bindless.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Textured Quad</h2>
                <p><resource key="samples.core.texturedQuad"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/TexturedQuadRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/TexturedQuad.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">04</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/core/pipelines-and-workloads.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Compute Shader</h2>
                <p><resource key="samples.core.computeShader"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/ComputeShaderRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/ComputeShader.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">05</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/core/pipelines-and-workloads.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Indirect Drawing</h2>
                <p><resource key="samples.core.indirectDrawing"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/IndirectDrawingRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/IndirectDrawing.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">06</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/core/pipelines-and-workloads.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Ray Tracing</h2>
                <p><resource key="samples.core.rayTracing"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/RayTracingRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/RayTracing.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="core">
                <div class="sample-card-top">
                    <span class="sample-index">07</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/core/pipelines-and-workloads.md"><resource key="samples.filter.core"></resource></a>
                </div>
                <h2>Mesh Shading</h2>
                <p><resource key="samples.core.meshShading"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/MeshShadingRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/MeshShading.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="ext">
                <div class="sample-card-top">
                    <span class="sample-index">08</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/extensions/imgui.md">ImGui</a>
                </div>
                <h2>ImGui</h2>
                <p><resource key="samples.extensions.imGui"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/ImGuiRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="ext">
                <div class="sample-card-top">
                    <span class="sample-index">09</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/extensions/skia.md">Skia</a>
                </div>
                <h2>Skia</h2>
                <p><resource key="samples.extensions.skia"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/SkiaRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="ext">
                <div class="sample-card-top">
                    <span class="sample-index">10</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/extensions/upscaling.md">Upscaling</a>
                </div>
                <h2>Super Resolution</h2>
                <p><resource key="samples.extensions.superResolution"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/SuperResolutionRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/SuperResolution.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="ext">
                <div class="sample-card-top">
                    <span class="sample-index">11</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/extensions/upscaling.md">Upscaling</a>
                </div>
                <h2>Ray Reconstruction</h2>
                <p><resource key="samples.extensions.rayReconstruction"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/RayReconstructionRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/RayReconstruction.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="ext">
                <div class="sample-card-top">
                    <span class="sample-index">12</span>
                    <a class="sample-tag sample-tag-link" href="~/guides/extensions/upscaling.md">Upscaling</a>
                </div>
                <h2>Frame Generation</h2>
                <p><resource key="samples.extensions.frameGeneration"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderers/FrameGenerationRenderer.cs" target="_blank" rel="noopener noreferrer">Renderer<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                    <a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Assets/Shaders/FrameGeneration.slang" target="_blank" rel="noopener noreferrer">Shader<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="exp">
                <div class="sample-card-top">
                    <span class="sample-index">EXP</span>
                    <a class="sample-tag sample-tag-link" href="https://github.com/qian-o/Zenith.NET/tree/master/sources/Experiments" target="_blank" rel="noopener noreferrer"><resource key="samples.filter.experiments"></resource></a>
                </div>
                <h2>CornellBox</h2>
                <p><resource key="samples.experiments.table.cornellBox"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/Zenith.NET/tree/master/sources/Experiments/CornellBox" target="_blank" rel="noopener noreferrer">sources/Experiments/CornellBox<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
            <article class="sample-card" data-sample-cat="exp">
                <div class="sample-card-top">
                    <span class="sample-index">EXP</span>
                    <a class="sample-tag sample-tag-link" href="https://github.com/qian-o/Zenith.NET/tree/master/sources/Experiments" target="_blank" rel="noopener noreferrer"><resource key="samples.filter.experiments"></resource></a>
                </div>
                <h2>InkCanvas</h2>
                <p><resource key="samples.experiments.table.inkCanvas"></resource></p>
                <div class="sample-links">
                    <a href="https://github.com/qian-o/Zenith.NET/tree/master/sources/Experiments/InkCanvas" target="_blank" rel="noopener noreferrer">sources/Experiments/InkCanvas<span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span></a>
                </div>
            </article>
        </div>
    </div>
    <footer class="samples-footer">
        <p><resource key="samples.host.body"><slot name="app"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/App.cs" target="_blank" rel="noopener noreferrer"><code>App.cs</code></a></slot><slot name="renderer"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Renderer.cs" target="_blank" rel="noopener noreferrer"><code>Renderer.cs</code></a></slot><slot name="imgui"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Handlers/ImGuiHandler.cs" target="_blank" rel="noopener noreferrer"><code>ImGuiHandler.cs</code></a></slot><slot name="cocoa"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Helpers/CocoaHelper.cs" target="_blank" rel="noopener noreferrer"><code>CocoaHelper.cs</code></a></slot></resource></p>
    </footer>
</div>
