---
title: '@home.title'
description: '@home.meta.description'
---

<div class="home-page">
    <section class="geist-hero">
        <div class="geist-hero-copy">
            <div class="geist-platforms">
                <span class="geist-dot" aria-hidden="true"></span>
                <span>DirectX 12 · Metal 4 · Vulkan 1.4</span>
            </div>
            <h1>Zenith.NET</h1>
            <p class="hero-lead">
                <resource key="home.introduction.description"></resource>
            </p>
            <div class="geist-hero-actions">
                <a class="btn-geist-primary" href="~/guides/getting-started/quickstart.md">
                    <resource key="home.cta.start"></resource>
                    <span class="btn-arrow" aria-hidden="true"><svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M3.25 8h9.5M8.75 4l4 4-4 4"/></svg></span>
                </a>
                <div class="hero-install">
                    <code><span class="hero-install-prompt">$</span> dotnet add package Zenith.NET</code>
                    <button aria-label="@ui.action.copy" class="hero-install-copy" data-copy-text="dotnet add package Zenith.NET" data-resource-label="ui.action.copy" type="button">
                        <svg class="geist-icon icon-copy" width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="5.5" y="5.5" width="8" height="8" rx="1.5"/><path d="M3.5 10.5h-1a1 1 0 0 1-1-1v-7a1 1 0 0 1 1-1h7a1 1 0 0 1 1 1v1"/></svg>
                        <svg class="geist-icon icon-check" width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3.25 8.5 6.5 11.75 12.75 4.75"/></svg>
                    </button>
                </div>
            </div>
        </div>
        <div class="geist-hero-stage" aria-hidden="true">
            <canvas class="geist-polyhedron" id="hero-polyhedron"></canvas>
        </div>
    </section>
    <div class="geist-hairline-wrap">
        <section class="geist-pillars-grid">
            <a class="geist-pillar" href="~/guides/getting-started/overview.md">
                <div class="geist-pillar-head">
                    <h2><resource key="home.capabilities.rhi.title"></resource></h2>
                    <span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span>
                </div>
                <p><resource key="home.capabilities.rhi.body"></resource></p>
                <code>DirectX 12 · Metal 4 · Vulkan 1.4</code>
            </a>
            <a class="geist-pillar" href="~/guides/core/shaders-and-bindless.md">
                <div class="geist-pillar-head">
                    <h2><resource key="home.capabilities.shaders.title"></resource></h2>
                    <span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span>
                </div>
                <p><resource key="home.capabilities.shaders.body"></resource></p>
                <code>Compiler · DXIL · MetalLib · SPIR-V</code>
            </a>
            <a class="geist-pillar" href="~/guides/extensions/imagesharp.md">
                <div class="geist-pillar-head">
                    <h2><resource key="home.capabilities.extensions.title"></resource></h2>
                    <span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span>
                </div>
                <p><resource key="home.capabilities.extensions.body"></resource></p>
                <code>ImageSharp · ImGui · Skia · Upscaling</code>
            </a>
            <a class="geist-pillar" href="~/guides/views/architecture.md">
                <div class="geist-pillar-head">
                    <h2><resource key="home.capabilities.views.title"></resource></h2>
                    <span class="cell-arrow" aria-hidden="true"><svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg></span>
                </div>
                <p><resource key="home.capabilities.views.body"></resource></p>
                <code>Avalonia · MAUI · Uno Platform · WinForms · WinUI 3 · WPF</code>
            </a>
        </section>
    </div>
</div>
