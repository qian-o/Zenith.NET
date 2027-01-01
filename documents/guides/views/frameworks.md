---
title: '@guides.views.frameworks.title'
description: '@guides.views.frameworks.description'
---

<h1 id="framework-integration"><resource key="guides.views.frameworks.title"></resource></h1>
<p><resource key="guides.views.frameworks.description"></resource></p>

<h2 id="support-matrix"><resource key="guides.views.frameworks.matrix.title"></resource></h2>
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

<h2 id="host-setup"><resource key="guides.views.frameworks.templates.title"></resource></h2>
<p>
    <resource key="guides.views.frameworks.templates.body">
        <slot name="zenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>ZenithView</code></a></slot>
        <slot name="renderView"><code>RenderView</code></slot>
        <slot name="present"><a class="xref" href="xref:Zenith.NET.Views.IZenithView.Present(Zenith.NET.Texture,Zenith.NET.TextureLayout,System.ReadOnlySpan{Zenith.NET.Submission})"><code>Present</code></a></slot>
        <slot name="useZenithView"><code>UseZenithView</code></slot>
    </resource>
</p>

# [Avalonia](#tab/avalonia)

<p><code>RenderView.cs</code></p>

```csharp
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Views;
using Zenith.NET.Views.Avalonia;
using Zenith.NET.Vulkan;

namespace MyApp;

public class RenderView : ZenithView
{
    private readonly Action<TimeSpan> frameCallback;

    private GraphicsContext? context;
    private Texture? texture;

    public RenderView()
    {
        frameCallback = OnFrame;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        if (context is not null)
        {
            return;
        }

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

        context.InitializeViews();
        texture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 512, 512, 1, SampleCount.Count1));

        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(frameCallback);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        if (context is not null)
        {
            context.WaitIdle();
            texture?.Dispose();
            texture = null;

            context.Dispose();
            context = null;
        }
    }

    private void OnFrame(TimeSpan elapsed)
    {
        if (context is null || texture is null)
        {
            return;
        }

        float pulse = 0.5f + (0.5f * MathF.Sin((float)elapsed.TotalSeconds * 2.0f));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
        commandBuffer.Transition(texture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.Clear(texture, clearColor)], null);
        commandBuffer.EndRenderPass();

        Present(texture, TextureLayout.ColorAttachment, commandBuffer.Submit());

        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(frameCallback);
    }
}
```

<p><code>MainWindow.axaml</code></p>

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="using:MyApp"
        x:Class="MyApp.MainWindow"
        Title="Zenith.NET - Avalonia"
        Width="960"
        Height="600">
    <local:RenderView />
</Window>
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

<p><code>RenderView.cs</code></p>

```csharp
using System.Diagnostics;
using System.Numerics;
using Zenith.NET;
using Zenith.NET.Views;
using Zenith.NET.Views.Maui;
#if ANDROID
using Zenith.NET.Vulkan;
#elif IOS || MACCATALYST
using Zenith.NET.Metal;
#else
using Zenith.NET.DirectX12;
#endif

namespace MyApp;

public class RenderView : ZenithView
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();

    private GraphicsContext? context;
    private Texture? texture;
    private IDispatcherTimer? timer;

    public RenderView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (context is not null)
        {
            return;
        }

#if ANDROID
        context = GraphicsContext.CreateVulkan(useValidationLayer: true);
#elif IOS || MACCATALYST
        context = GraphicsContext.CreateMetal(useValidationLayer: true);
#else
        context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
#endif

        context.InitializeViews();
        texture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 512, 512, 1, SampleCount.Count1));

        timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16);
        timer.Tick += OnTick;
        timer.Start();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (timer is not null)
        {
            timer.Stop();
            timer.Tick -= OnTick;
            timer = null;
        }

        if (context is not null)
        {
            context.WaitIdle();
            texture?.Dispose();
            texture = null;

            context.Dispose();
            context = null;
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (context is null || texture is null)
        {
            return;
        }

        float pulse = 0.5f + (0.5f * MathF.Sin((float)stopwatch.Elapsed.TotalSeconds * 2.0f));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
        commandBuffer.Transition(texture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.Clear(texture, clearColor)], null);
        commandBuffer.EndRenderPass();

        Present(texture, TextureLayout.ColorAttachment, commandBuffer.Submit());
    }
}
```

<p><code>MainPage.xaml</code></p>

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:MyApp"
             x:Class="MyApp.MainPage">
    <local:RenderView />
</ContentPage>
```

# [Uno Platform](#tab/uno)

<p><code>RenderView.cs</code></p>

```csharp
using System.Diagnostics;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Views;
using Zenith.NET.Views.WinUI;
using Zenith.NET.Vulkan;

namespace MyApp;

public partial class RenderView : ZenithView
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();

    private GraphicsContext? context;
    private Texture? texture;

    public RenderView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (context is not null)
        {
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        }
        else if (OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst())
        {
            context = GraphicsContext.CreateMetal(useValidationLayer: true);
        }
        else
        {
            context = GraphicsContext.CreateVulkan(useValidationLayer: true);
        }

        context.InitializeViews();
        texture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 512, 512, 1, SampleCount.Count1));

        CompositionTarget.Rendering += OnRendering;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;

        if (context is not null)
        {
            context.WaitIdle();
            texture?.Dispose();
            texture = null;

            context.Dispose();
            context = null;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        if (context is null || texture is null)
        {
            return;
        }

        float pulse = 0.5f + (0.5f * MathF.Sin((float)stopwatch.Elapsed.TotalSeconds * 2.0f));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
        commandBuffer.Transition(texture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.Clear(texture, clearColor)], null);
        commandBuffer.EndRenderPass();

        Present(texture, TextureLayout.ColorAttachment, commandBuffer.Submit());
    }
}
```

<p><code>MainPage.xaml</code></p>

```xml
<Page xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:local="using:MyApp"
      x:Class="MyApp.MainPage">
    <local:RenderView />
</Page>
```

# [WinForms](#tab/winforms)

<p><code>RenderView.cs</code></p>

```csharp
using System.Diagnostics;
using System.Numerics;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Views;
using Zenith.NET.Views.WinForms;
using FormsTimer = System.Windows.Forms.Timer;

namespace MyApp;

public class RenderView : ZenithView
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly FormsTimer timer = new() { Interval = 16 };

    private GraphicsContext? context;
    private Texture? texture;

    public RenderView()
    {
        timer.Tick += OnTick;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        if (context is not null)
        {
            return;
        }

        context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        context.InitializeViews();
        texture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 512, 512, 1, SampleCount.Count1));

        timer.Start();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        timer.Stop();

        base.OnHandleDestroyed(e);

        if (context is not null)
        {
            context.WaitIdle();
            texture?.Dispose();
            texture = null;

            context.Dispose();
            context = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (context is null || texture is null)
        {
            return;
        }

        float pulse = 0.5f + (0.5f * MathF.Sin((float)stopwatch.Elapsed.TotalSeconds * 2.0f));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
        commandBuffer.Transition(texture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.Clear(texture, clearColor)], null);
        commandBuffer.EndRenderPass();

        Present(texture, TextureLayout.ColorAttachment, commandBuffer.Submit());
    }
}
```

<p><code>MainForm.cs</code></p>

```csharp
namespace MyApp;

public class MainForm : Form
{
    public MainForm()
    {
        Text = "Zenith.NET - WinForms";
        ClientSize = new(960, 600);

        Controls.Add(new RenderView { Dock = DockStyle.Fill });
    }
}
```

# [WinUI 3](#tab/winui)

<p><code>RenderView.cs</code></p>

```csharp
using System.Diagnostics;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Views;
using Zenith.NET.Views.WinUI;

namespace MyApp;

public partial class RenderView : ZenithView
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();

    private GraphicsContext? context;
    private Texture? texture;

    public RenderView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (context is not null)
        {
            return;
        }

        context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        context.InitializeViews();
        texture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 512, 512, 1, SampleCount.Count1));

        CompositionTarget.Rendering += OnRendering;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;

        if (context is not null)
        {
            context.WaitIdle();
            texture?.Dispose();
            texture = null;

            context.Dispose();
            context = null;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        if (context is null || texture is null)
        {
            return;
        }

        float pulse = 0.5f + (0.5f * MathF.Sin((float)stopwatch.Elapsed.TotalSeconds * 2.0f));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
        commandBuffer.Transition(texture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.Clear(texture, clearColor)], null);
        commandBuffer.EndRenderPass();

        Present(texture, TextureLayout.ColorAttachment, commandBuffer.Submit());
    }
}
```

<p><code>MainWindow.xaml</code></p>

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="using:MyApp"
        x:Class="MyApp.MainWindow"
        Title="Zenith.NET - WinUI 3">
    <local:RenderView />
</Window>
```

# [WPF](#tab/wpf)

<p><code>RenderView.cs</code></p>

```csharp
using System.Diagnostics;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Views;
using Zenith.NET.Views.WPF;
using PixelFormat = Zenith.NET.PixelFormat;

namespace MyApp;

public class RenderView : ZenithView
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();

    private GraphicsContext? context;
    private Texture? texture;

    public RenderView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (context is not null)
        {
            return;
        }

        context = GraphicsContext.CreateDirectX12(useValidationLayer: true);
        context.InitializeViews();
        texture = context.CreateTexture(TextureDesc.ColorAttachment(PixelFormat.R8G8B8A8UNorm, 512, 512, 1, SampleCount.Count1));

        CompositionTarget.Rendering += OnRendering;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;

        if (context is not null)
        {
            context.WaitIdle();
            texture?.Dispose();
            texture = null;

            context.Dispose();
            context = null;
        }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (context is null || texture is null)
        {
            return;
        }

        float pulse = 0.5f + (0.5f * MathF.Sin((float)stopwatch.Elapsed.TotalSeconds * 2.0f));
        Vector4 clearColor = new(0.05f, 0.08f + (pulse * 0.12f), 0.16f + (pulse * 0.14f), 1.0f);

        CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();
        commandBuffer.Transition(texture, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
        commandBuffer.BeginRenderPass([ColorAttachment.Clear(texture, clearColor)], null);
        commandBuffer.EndRenderPass();

        Present(texture, TextureLayout.ColorAttachment, commandBuffer.Submit());
    }
}
```

<p><code>MainWindow.xaml</code></p>

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:MyApp"
        x:Class="MyApp.MainWindow"
        Title="Zenith.NET - WPF"
        Width="960"
        Height="600">
    <local:RenderView />
</Window>
```

***
