---
title: '@overview.title'
description: '@overview.description'
---

<h1 id="architecture-and-packages">
    <resource key="overview.title"></resource>
</h1>
<p>
    <resource key="overview.description"></resource>
</p>

<h2 id="architecture">
    <resource key="overview.architecture.title"></resource>
</h2>
<p>
    <resource key="overview.architecture.intro"></resource>
</p>

```mermaid
flowchart TD
    App["Application"]
    App --> Views["Zenith.NET.Views.* (Avalonia / MAUI / Uno / WinForms / WinUI / WPF)"]
    App --> Ext["Zenith.NET.Extensions.* (ImageSharp / ImGui / Skia / Upscaling)"]
    App --> Core["Zenith.NET (Core RHI)"]
    App --> Compiler["Zenith.NET.Compiler (Slang -> DXIL / MetalLib / SPIR-V)"]
    Views --> Core
    Ext --> Core
    Core --> DX12["Zenith.NET.DirectX12"]
    Core --> Metal["Zenith.NET.Metal"]
    Core --> Vulkan["Zenith.NET.Vulkan"]
```

<h2 id="packages">
    <resource key="overview.packages.title"></resource>
</h2>
<p>
    <resource key="overview.packages.intro"></resource>
</p>

<h3 id="core-and-backends">
    <resource key="overview.packages.core.title"></resource>
</h3>
<table>
    <thead>
        <tr>
            <th><resource key="overview.table.package"></resource></th>
            <th><resource key="overview.table.purpose"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><code>Zenith.NET</code></td>
            <td><resource key="overview.packages.core.zenith"></resource></td>
        </tr>
        <tr>
            <td><code>Zenith.NET.Compiler</code></td>
            <td><resource key="overview.packages.core.compiler"></resource></td>
        </tr>
        <tr>
            <td><code>Zenith.NET.DirectX12</code></td>
            <td><resource key="overview.packages.core.directx12"></resource></td>
        </tr>
        <tr>
            <td><code>Zenith.NET.Metal</code></td>
            <td><resource key="overview.packages.core.metal"></resource></td>
        </tr>
        <tr>
            <td><code>Zenith.NET.Vulkan</code></td>
            <td><resource key="overview.packages.core.vulkan"></resource></td>
        </tr>
    </tbody>
</table>

<h3 id="extensions-packages">
    <resource key="overview.packages.extensions.title"></resource>
</h3>
<table>
    <thead>
        <tr>
            <th><resource key="overview.table.package"></resource></th>
            <th><resource key="overview.table.purpose"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a href="~/guides/extensions/imagesharp.md"><code>Zenith.NET.Extensions.ImageSharp</code></a></td>
            <td><resource key="overview.packages.extensions.imageSharp"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/extensions/imgui.md"><code>Zenith.NET.Extensions.ImGui</code></a></td>
            <td><resource key="overview.packages.extensions.imGui"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/extensions/skia.md"><code>Zenith.NET.Extensions.Skia</code></a></td>
            <td><resource key="overview.packages.extensions.skia"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/extensions/upscaling.md"><code>Zenith.NET.Extensions.Upscaling</code></a></td>
            <td><resource key="overview.packages.extensions.upscaling"></resource></td>
        </tr>
    </tbody>
</table>

<h3 id="views-packages">
    <resource key="overview.packages.views.title"></resource>
</h3>
<table>
    <thead>
        <tr>
            <th><resource key="overview.table.package"></resource></th>
            <th><resource key="overview.table.purpose"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a href="~/guides/views/architecture.md"><code>Zenith.NET.Views</code></a></td>
            <td><resource key="overview.packages.views.base"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.Avalonia</code></a></td>
            <td><resource key="overview.packages.views.avalonia"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.Maui</code></a></td>
            <td><resource key="overview.packages.views.maui"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.WinForms</code></a></td>
            <td><resource key="overview.packages.views.winForms"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.WinUI</code></a></td>
            <td><resource key="overview.packages.views.winUI"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.WPF</code></a></td>
            <td><resource key="overview.packages.views.wpf"></resource></td>
        </tr>
    </tbody>
</table>

<h2 id="requirements">
    <resource key="overview.requirements.title"></resource>
</h2>
<p>
    <resource key="overview.requirements.intro"></resource>
</p>
<table>
    <thead>
        <tr>
            <th><resource key="overview.requirements.platform"></resource></th>
            <th><resource key="overview.requirements.graphicsApi"></resource></th>
            <th><resource key="overview.requirements.minimum"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td>Windows</td>
            <td>DirectX 12 / Vulkan 1.4</td>
            <td><resource key="overview.requirements.windows"></resource></td>
        </tr>
        <tr>
            <td>macOS / iOS / MacCatalyst</td>
            <td>Metal 4</td>
            <td><resource key="overview.requirements.apple"></resource></td>
        </tr>
        <tr>
            <td>Linux (Wayland / X11) / Android</td>
            <td>Vulkan 1.4</td>
            <td><resource key="overview.requirements.vulkan"></resource></td>
        </tr>
    </tbody>
</table>
