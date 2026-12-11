---
title: '@guides.views.frameworks.title'
description: '@guides.views.frameworks.description'
---

<h1 id="framework-integration">
    <resource key="guides.views.frameworks.title"></resource>
</h1>
<p>
    <resource key="guides.views.frameworks.description"></resource>
</p>

<h2 id="support-matrix">
    <resource key="guides.views.frameworks.matrix.title"></resource>
</h2>
<table>
    <thead>
        <tr>
            <th><resource key="guides.views.frameworks.matrix.table.framework"></resource></th>
            <th><resource key="guides.views.frameworks.matrix.table.package"></resource></th>
            <th><resource key="guides.views.frameworks.matrix.table.platforms"></resource></th>
        </tr>
    </thead>
    <tbody>
        <tr>
            <td>Avalonia</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.Avalonia.ZenithView"><code>Zenith.NET.Views.Avalonia</code></a></td>
            <td>Windows, macOS, Linux</td>
        </tr>
        <tr>
            <td>MAUI</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.Maui.ZenithView"><code>Zenith.NET.Views.Maui</code></a></td>
            <td>Windows, iOS, Mac Catalyst, Android</td>
        </tr>
        <tr>
            <td>Uno Platform</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WinUI.ZenithView"><code>Zenith.NET.Views.WinUI</code></a></td>
            <td>Windows, macOS, Linux, iOS, Android</td>
        </tr>
        <tr>
            <td>WinForms</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WinForms.ZenithView"><code>Zenith.NET.Views.WinForms</code></a></td>
            <td>Windows</td>
        </tr>
        <tr>
            <td>WinUI 3</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WinUI.ZenithView"><code>Zenith.NET.Views.WinUI</code></a></td>
            <td>Windows</td>
        </tr>
        <tr>
            <td>WPF</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WPF.ZenithView"><code>Zenith.NET.Views.WPF</code></a></td>
            <td>Windows</td>
        </tr>
    </tbody>
</table>

<h2 id="shared-scene">
    <resource key="guides.views.frameworks.renderer.title"></resource>
</h2>
<p>
    <resource key="guides.views.frameworks.renderer.body">
        <slot name="iZenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>IZenithView</code></a></slot>
        <slot name="renderRequested"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.RenderRequested"><code>RenderRequested</code></a></slot>
    </resource>
</p>

<p><code>AppRenderer.cs</code></p>

```csharp
using System.Numerics;
using Zenith.NET;
using Zenith.NET.Views;

namespace MyApp;

public class AppRenderer(GraphicsContext context) : DisposableObject
{
    public GraphicsContext Context { get; } = context;

    public void Attach(IZenithView view)
    {
        view.GraphicsContext = Context;
        view.RenderRequested += OnRenderRequested;
    }

    public void Detach(IZenithView view)
    {
        view.RenderRequested -= OnRenderRequested;
        view.GraphicsContext = null;
    }

    protected override void Destroy()
    {
        Context.Dispose();
    }

    private static void OnRenderRequested(object? sender, RenderEventArgs args)
    {
        float pulse = 0.5f + (0.5f * MathF.Sin((float)args.TotalSeconds));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        args.CommandBuffer.BeginRenderPass([ColorAttachment.Clear(args.Drawable, clearColor)], null);
        args.CommandBuffer.EndRenderPass();
    }
}
```

<h2 id="host-setup">
    <resource key="guides.views.frameworks.templates.title"></resource>
</h2>
<p>
    <resource key="guides.views.frameworks.templates.body">
        <slot name="zenithView"><code>ZenithView</code></slot>
        <slot name="appRenderer"><code>AppRenderer</code></slot>
    </resource>
</p>

# [Avalonia](#tab/avalonia)

<p><code>MainWindow.axaml</code></p>

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:zenith="using:Zenith.NET.Views.Avalonia"
        x:Class="MyApp.MainWindow"
        Title="Zenith.NET - Avalonia">
    <zenith:ZenithView x:Name="Viewport" />
</Window>
```

<p><code>MainWindow.axaml.cs</code></p>

```csharp
using Avalonia.Controls;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;

namespace MyApp;

public partial class MainWindow : Window
{
    private readonly AppRenderer renderer;

    public MainWindow()
    {
        InitializeComponent();

        GraphicsContext context;
        if (OperatingSystem.IsWindows())
        {
            context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        }
        else if (OperatingSystem.IsMacOS())
        {
            context = GraphicsContext.CreateMetal(useValidationLayer: true);
        }
        else
        {
            context = GraphicsContext.CreateVulkan(useValidationLayer: true);
        }

        renderer = new(context);
        renderer.Attach(Viewport);

        Closed += (_, _) =>
        {
            renderer.Detach(Viewport);
            renderer.Dispose();
        };
    }
}
```

# [MAUI](#tab/maui)

<p><code>MauiProgram.cs</code></p>

```csharp
using Zenith.NET.Views.Maui;

namespace MyApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        return MauiApp.CreateBuilder()
                      .UseMauiApp<App>()
                      .UseZenithView()
                      .Build();
    }
}
```

<p><code>MainPage.xaml</code></p>

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:zenith="clr-namespace:Zenith.NET.Views.Maui;assembly=Zenith.NET.Views.Maui"
             x:Class="MyApp.MainPage">
    <zenith:ZenithView x:Name="Viewport" />
</ContentPage>
```

<p><code>MainPage.xaml.cs</code></p>

```csharp
using Zenith.NET;
#if ANDROID
using Zenith.NET.Vulkan;
#elif IOS || MACCATALYST
using Zenith.NET.Metal;
#else
using Zenith.NET.DirectX12;
#endif

namespace MyApp;

public partial class MainPage : ContentPage
{
    private readonly AppRenderer renderer;

    public MainPage()
    {
        InitializeComponent();

#if ANDROID
        GraphicsContext context = GraphicsContext.CreateVulkan(useValidationLayer: true);
#elif IOS || MACCATALYST
        GraphicsContext context = GraphicsContext.CreateMetal(useValidationLayer: true);
#else
        GraphicsContext context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
#endif

        renderer = new(context);
        renderer.Attach(Viewport);
    }
}
```

# [Uno Platform](#tab/uno)

<p><code>MainPage.xaml</code></p>

```xml
<Page xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:zenith="using:Zenith.NET.Views.WinUI"
      x:Class="MyApp.MainPage">
    <zenith:ZenithView x:Name="Viewport" />
</Page>
```

<p><code>MainPage.xaml.cs</code></p>

```csharp
using Microsoft.UI.Xaml.Controls;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;

namespace MyApp;

public partial class MainPage : Page
{
    private readonly AppRenderer renderer;

    public MainPage()
    {
        InitializeComponent();

        GraphicsContext context;
        if (OperatingSystem.IsWindows())
        {
            context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        }
        else if (OperatingSystem.IsMacOS() || OperatingSystem.IsIOS())
        {
            context = GraphicsContext.CreateMetal(useValidationLayer: true);
        }
        else
        {
            context = GraphicsContext.CreateVulkan(useValidationLayer: true);
        }

        renderer = new(context);
        renderer.Attach(Viewport);
    }
}
```

# [WinForms](#tab/winforms)

<p><code>MainForm.cs</code></p>

```csharp
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Views.WinForms;

namespace MyApp;

public class MainForm : Form
{
    private readonly ZenithView viewport;
    private readonly AppRenderer renderer;

    public MainForm()
    {
        Text = "Zenith.NET - WinForms";
        ClientSize = new(960, 600);

        viewport = new() { Dock = DockStyle.Fill };
        Controls.Add(viewport);

        renderer = new(GraphicsContext.CreateDirectX12(useValidationLayer: true));
        renderer.Attach(viewport);
    }

    protected override void OnFormClosed(FormClosedEventArgs args)
    {
        renderer.Detach(viewport);
        renderer.Dispose();

        base.OnFormClosed(args);
    }
}
```

# [WinUI 3](#tab/winui)

<p><code>MainWindow.xaml</code></p>

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:zenith="using:Zenith.NET.Views.WinUI"
        x:Class="MyApp.MainWindow">
    <zenith:ZenithView x:Name="Viewport" />
</Window>
```

<p><code>MainWindow.xaml.cs</code></p>

```csharp
using Microsoft.UI.Xaml;
using Zenith.NET;
using Zenith.NET.DirectX12;

namespace MyApp;

public partial class MainWindow : Window
{
    private readonly AppRenderer renderer;

    public MainWindow()
    {
        InitializeComponent();

        renderer = new(GraphicsContext.CreateDirectX12(useValidationLayer: true));
        renderer.Attach(Viewport);

        Closed += (_, _) =>
        {
            renderer.Detach(Viewport);
            renderer.Dispose();
        };
    }
}
```

# [WPF](#tab/wpf)

<p><code>MainWindow.xaml</code></p>

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:zenith="clr-namespace:Zenith.NET.Views.WPF;assembly=Zenith.NET.Views.WPF"
        x:Class="MyApp.MainWindow"
        Title="Zenith.NET - WPF"
        Width="960"
        Height="600">
    <zenith:ZenithView x:Name="Viewport" />
</Window>
```

<p><code>MainWindow.xaml.cs</code></p>

```csharp
using System.Windows;
using Zenith.NET;
using Zenith.NET.DirectX12;

namespace MyApp;

public partial class MainWindow : Window
{
    private readonly AppRenderer renderer;

    public MainWindow()
    {
        InitializeComponent();

        renderer = new(GraphicsContext.CreateDirectX12(useValidationLayer: true));
        renderer.Attach(Viewport);

        Closed += (_, _) =>
        {
            renderer.Detach(Viewport);
            renderer.Dispose();
        };
    }
}
```

***
