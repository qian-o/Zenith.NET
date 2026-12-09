---
title: '@viewsFrameworks.title'
description: '@viewsFrameworks.description'
---

<h1 id="framework-integration">
    <resource key="viewsFrameworks.title"></resource>
</h1>
<p>
    <resource key="viewsFrameworks.description"></resource>
</p>

<h2 id="support-matrix">
    <resource key="viewsFrameworks.matrix.title"></resource>
</h2>
<table>
    <thead>
        <tr>
            <th><resource key="viewsFrameworks.matrix.framework"></resource></th>
            <th><resource key="viewsFrameworks.matrix.package"></resource></th>
            <th><resource key="viewsFrameworks.matrix.platforms"></resource></th>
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
            <td>Android, iOS, MacCatalyst, Windows</td>
        </tr>
        <tr>
            <td>Uno Platform</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WinUI.ZenithView"><code>Zenith.NET.Views.WinUI</code></a></td>
            <td>Windows, macOS, Linux, Android, iOS</td>
        </tr>
        <tr>
            <td>WinForms</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WinForms.ZenithView"><code>Zenith.NET.Views.WinForms</code></a></td>
            <td>Windows</td>
        </tr>
        <tr>
            <td>WinUI 3</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WinUI.ZenithView"><code>Zenith.NET.Views.WinUI</code></a></td>
            <td>Windows (Windows App SDK)</td>
        </tr>
        <tr>
            <td>WPF</td>
            <td><a class="xref" href="xref:Zenith.NET.Views.WPF.ZenithView"><code>Zenith.NET.Views.WPF</code></a></td>
            <td>Windows</td>
        </tr>
    </tbody>
</table>

<h2 id="shared-scene">
    <resource key="viewsFrameworks.shared.title"></resource>
</h2>
<p>
    <resource key="viewsFrameworks.shared.body">
        <slot name="iZenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>IZenithView</code></a></slot>
        <slot name="renderRequested"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.RenderRequested"><code>RenderRequested</code></a></slot>
    </resource>
</p>

```csharp
// AppRenderer.cs
using System.Numerics;
using Zenith.NET;
using Zenith.NET.Views;

public class AppRenderer : DisposableObject
{
    public AppRenderer(GraphicsContext context)
    {
        Context = context;
    }

    public GraphicsContext Context { get; }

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

    private void OnRenderRequested(object? sender, RenderEventArgs args)
    {
        float pulse = 0.5f + (0.5f * MathF.Sin((float)args.TotalSeconds));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        args.CommandBuffer.BeginRenderPass([ColorAttachment.Clear(args.Drawable, clearColor)], null);
        // Record draw commands using args.Drawable.Desc.Width / Height / Format.
        args.CommandBuffer.EndRenderPass();
    }

    protected override void Destroy()
    {
        Context.GraphicsQueue.Timeline.Signal().Wait();
        Context.Dispose();
    }
}
```

<h2 id="host-setup">
    <resource key="viewsFrameworks.hosts.title"></resource>
</h2>

# [Avalonia](#tab/avalonia)

```xml
<!-- MainWindow.axaml -->
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:zenith="using:Zenith.NET.Views.Avalonia"
        x:Class="MyApp.MainWindow"
        Title="Zenith.NET - Avalonia">
    <zenith:ZenithView x:Name="Viewport" />
</Window>
```

```csharp
// MainWindow.axaml.cs
using Avalonia.Controls;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;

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

```csharp
// MauiProgram.cs
using Zenith.NET.Views.Maui;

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

```xml
<!-- MainPage.xaml -->
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:zenith="clr-namespace:Zenith.NET.Views.Maui;assembly=Zenith.NET.Views.Maui"
             x:Class="MyApp.MainPage">
    <zenith:ZenithView x:Name="Viewport" />
</ContentPage>
```

```csharp
// MainPage.xaml.cs
using Zenith.NET;
#if ANDROID
using Zenith.NET.Vulkan;
#elif IOS || MACCATALYST
using Zenith.NET.Metal;
#else
using Zenith.NET.DirectX12;
#endif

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

```xml
<!-- MainPage.xaml -->
<Page xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:zenith="using:Zenith.NET.Views.WinUI"
      x:Class="MyApp.MainPage">
    <zenith:ZenithView x:Name="Viewport" />
</Page>
```

```csharp
// MainPage.xaml.cs
using Microsoft.UI.Xaml.Controls;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;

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

```csharp
// MainForm.cs
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Views.WinForms;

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

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        renderer.Detach(viewport);
        renderer.Dispose();
        base.OnFormClosed(e);
    }
}
```

# [WinUI 3](#tab/winui)

```xml
<!-- MainWindow.xaml -->
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:zenith="using:Zenith.NET.Views.WinUI"
        x:Class="MyApp.MainWindow">
    <zenith:ZenithView x:Name="Viewport" />
</Window>
```

```csharp
// MainWindow.xaml.cs
using Microsoft.UI.Xaml;
using Zenith.NET;
using Zenith.NET.DirectX12;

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

```xml
<!-- MainWindow.xaml -->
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

```csharp
// MainWindow.xaml.cs
using System.Windows;
using Zenith.NET;
using Zenith.NET.DirectX12;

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
