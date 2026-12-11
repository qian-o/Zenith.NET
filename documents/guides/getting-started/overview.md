---
title: '@guides.gettingStarted.overview.title'
description: '@guides.gettingStarted.overview.description'
---

<h1 id="architecture-and-packages"><resource key="guides.gettingStarted.overview.title"></resource></h1>
<p><resource key="guides.gettingStarted.overview.description"></resource></p>

<h2 id="architecture"><resource key="guides.gettingStarted.overview.architecture.title"></resource></h2>
<p><resource key="guides.gettingStarted.overview.architecture.body"></resource></p>

```mermaid
flowchart TD
    App["Application"]
    App --> Views["Zenith.NET.Views.*"]
    App --> Ext["Zenith.NET.Extensions.*"]
    App --> Core["Zenith.NET"]
    App --> Compiler["Zenith.NET.Compiler"]
    Views --> Core
    Ext --> Core
    Core --> DX12["Zenith.NET.DirectX12"]
    Core --> Metal["Zenith.NET.Metal"]
    Core --> Vulkan["Zenith.NET.Vulkan"]
```

<h2 id="packages"><resource key="guides.gettingStarted.overview.packages.title"></resource></h2>
<p>
    <resource key="guides.gettingStarted.overview.packages.body">
        <slot name="core"><a href="~/api/Zenith.NET.yml"><code>Zenith.NET</code></a></slot>
    </resource>
</p>

<h3 id="core-and-graphics-apis"><resource key="guides.gettingStarted.overview.packages.core.title"></resource></h3>
<table>
    <thead>
        <tr>
            <th><resource key="guides.gettingStarted.overview.packages.table.package"></resource></th>
            <th><resource key="guides.gettingStarted.overview.packages.table.purpose"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a href="~/api/Zenith.NET.yml"><code>Zenith.NET</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.core.zenith"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/core/shaders-and-bindless.md"><code>Zenith.NET.Compiler</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.core.compiler"></resource></td>
        </tr>
        <tr>
            <td><a href="~/api/Zenith.NET.DirectX12.yml"><code>Zenith.NET.DirectX12</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.core.directx12"></resource></td>
        </tr>
        <tr>
            <td><a href="~/api/Zenith.NET.Metal.yml"><code>Zenith.NET.Metal</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.core.metal"></resource></td>
        </tr>
        <tr>
            <td><a href="~/api/Zenith.NET.Vulkan.yml"><code>Zenith.NET.Vulkan</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.core.vulkan"></resource></td>
        </tr>
    </tbody>
</table>

<h3 id="extensions-packages"><resource key="guides.gettingStarted.overview.packages.extensions.title"></resource></h3>
<table>
    <thead>
        <tr>
            <th><resource key="guides.gettingStarted.overview.packages.table.package"></resource></th>
            <th><resource key="guides.gettingStarted.overview.packages.table.purpose"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a href="~/guides/extensions/imagesharp.md"><code>Zenith.NET.Extensions.ImageSharp</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.extensions.imageSharp"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/extensions/imgui.md"><code>Zenith.NET.Extensions.ImGui</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.extensions.imGui"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/extensions/skia.md"><code>Zenith.NET.Extensions.Skia</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.extensions.skia"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/extensions/upscaling.md"><code>Zenith.NET.Extensions.Upscaling</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.extensions.upscaling"></resource></td>
        </tr>
    </tbody>
</table>

<h3 id="views-packages"><resource key="guides.gettingStarted.overview.packages.views.title"></resource></h3>
<table>
    <thead>
        <tr>
            <th><resource key="guides.gettingStarted.overview.packages.table.package"></resource></th>
            <th><resource key="guides.gettingStarted.overview.packages.table.purpose"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td><a href="~/guides/views/architecture.md"><code>Zenith.NET.Views</code></a></td>
            <td>
                <resource key="guides.gettingStarted.overview.packages.views.base">
                    <slot name="iZenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>IZenithView</code></a></slot>
                    <slot name="frameScheduler"><a class="xref" href="xref:Zenith.NET.Views.FrameScheduler"><code>FrameScheduler</code></a></slot>
                </resource>
            </td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.Avalonia</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.views.avalonia"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.Maui</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.views.maui"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.WinForms</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.views.winForms"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.WinUI</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.views.winUI"></resource></td>
        </tr>
        <tr>
            <td><a href="~/guides/views/frameworks.md"><code>Zenith.NET.Views.WPF</code></a></td>
            <td><resource key="guides.gettingStarted.overview.packages.views.wpf"></resource></td>
        </tr>
    </tbody>
</table>

<h2 id="requirements"><resource key="guides.gettingStarted.overview.requirements.title"></resource></h2>
<p><resource key="guides.gettingStarted.overview.requirements.body"></resource></p>

<table>
    <thead>
        <tr>
            <th><resource key="guides.gettingStarted.overview.requirements.table.graphicsApi"></resource></th>
            <th><resource key="guides.gettingStarted.overview.requirements.table.platform"></resource></th>
            <th><resource key="guides.gettingStarted.overview.requirements.table.minimum"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td>DirectX 12</td>
            <td>Windows</td>
            <td><resource key="guides.gettingStarted.overview.requirements.table.directx12"></resource></td>
        </tr>
        <tr>
            <td>Metal 4</td>
            <td>macOS, iOS, Mac Catalyst</td>
            <td><resource key="guides.gettingStarted.overview.requirements.table.metal"></resource></td>
        </tr>
        <tr>
            <td>Vulkan 1.4</td>
            <td>Windows, Linux, Android</td>
            <td><resource key="guides.gettingStarted.overview.requirements.table.vulkan"></resource></td>
        </tr>
    </tbody>
</table>
