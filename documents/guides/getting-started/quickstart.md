---
title: '@guides.gettingStarted.quickstart.title'
description: '@guides.gettingStarted.quickstart.description'
---

<h1 id="quickstart">
    <resource key="guides.gettingStarted.quickstart.title"></resource>
</h1>
<p>
    <resource key="guides.gettingStarted.quickstart.description"></resource>
</p>

<h2 id="setup">
    <resource key="guides.gettingStarted.quickstart.setup.title"></resource>
</h2>
<p>
    <resource key="guides.gettingStarted.quickstart.setup.body">
        <slot name="csproj"><code>Quickstart.csproj</code></slot>
        <slot name="allowUnsafe"><code>AllowUnsafeBlocks</code></slot>
    </resource>
</p>

```sh
dotnet new console -n Quickstart
cd Quickstart
dotnet add package Silk.NET.Windowing
dotnet add package Zenith.NET.Compiler
dotnet add package Zenith.NET.DirectX12
dotnet add package Zenith.NET.Metal
dotnet add package Zenith.NET.Vulkan
```

```xml
<PropertyGroup>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
</PropertyGroup>
```

<p>
    <resource key="guides.gettingStarted.quickstart.setup.macos">
        <slot name="cocoaHelper"><a href="https://github.com/qian-o/ZenithTutorials/blob/master/ZenithTutorials/Helpers/CocoaHelper.cs"><code>CocoaHelper.cs</code></a></slot>
        <slot name="metalLayer"><code>CAMetalLayer</code></slot>
        <slot name="surfaceApple"><a class="xref" href="xref:Zenith.NET.Surface.Apple(System.IntPtr,System.UInt32,System.UInt32)"><code>Surface.Apple</code></a></slot>
    </resource>
</p>

<h2 id="minimal-application">
    <resource key="guides.gettingStarted.quickstart.application.title"></resource>
</h2>
<p>
    <resource key="guides.gettingStarted.quickstart.application.body">
        <slot name="program"><code>Program.cs</code></slot>
        <slot name="compileFromSource"><a class="xref" href="xref:Zenith.NET.ZenithCompiler.CompileFromSource(Zenith.NET.GraphicsApi,System.String,System.String,System.Collections.Generic.Dictionary{System.String,System.String},System.String[])"><code>ZenithCompiler.CompileFromSource</code></a></slot>
    </resource>
</p>

```csharp
using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.Windowing;
using Zenith.NET;
using Zenith.NET.DirectX12;
using Zenith.NET.Metal;
using Zenith.NET.Vulkan;
using Buffer = Zenith.NET.Buffer;

const string ShaderSource = """
    struct VSInput
    {
        float3 Position : POSITION0;

        float4 Color : COLOR0;
    };

    struct FSInput
    {
        float4 Position : SV_POSITION;

        float4 Color : COLOR0;
    };

    [shader("vertex")]
    FSInput MainVS(VSInput input)
    {
        FSInput output;
        output.Position = float4(input.Position, 1.0);
        output.Color = input.Color;

        return output;
    }

    [shader("fragment")]
    float4 MainFS(FSInput input) : SV_TARGET
    {
        return input.Color;
    }
    """;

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

context.ValidationMessage += static (_, args) => Console.WriteLine($"[{args.Severity}] {args.Message}");

IWindow window = Window.Create(WindowOptions.Default with
{
    API = GraphicsAPI.None,
    Title = "Zenith.NET - Quickstart"
});
window.Initialize();
window.Center();

uint width = (uint)window.FramebufferSize.X;
uint height = (uint)window.FramebufferSize.Y;

Surface surface;
if (OperatingSystem.IsWindows())
{
    surface = Surface.Win32(window.Native!.Win32!.Value.Hwnd, width, height);
}
else if (OperatingSystem.IsMacOS())
{
    surface = Surface.Apple(CocoaHelper.CreateLayer(window.Native!.Cocoa!.Value), width, height);
}
else if (window.Native!.Wayland is (nint display, nint waylandSurface))
{
    surface = Surface.Wayland(display, waylandSurface, width, height);
}
else
{
    surface = Surface.Xlib(window.Native.X11!.Value.Display, (nint)window.Native.X11.Value.Window, width, height);
}

SwapChain swapChain = context.CreateSwapChain(new()
{
    Surface = surface,
    Format = PixelFormat.B8G8R8A8UNorm,
    IsVerticalSyncEnabled = true
});

Vertex[] vertices =
[
    new(new(0.0f, 0.6f, 0.0f), new(0.95f, 0.05f, 0.16f, 1.0f)),
    new(new(0.6f, -0.5f, 0.0f), new(0.02f, 0.72f, 0.36f, 1.0f)),
    new(new(-0.6f, -0.5f, 0.0f), new(0.04f, 0.20f, 0.96f, 1.0f))
];

Buffer vertexBuffer;
unsafe
{
    uint sizeInBytes = (uint)(sizeof(Vertex) * vertices.Length);

    vertexBuffer = context.CreateBuffer(new()
    {
        SizeInBytes = sizeInBytes,
        StrideInBytes = (uint)sizeof(Vertex),
        Usages = BufferUsages.Vertex,
        Residency = MemoryResidency.CpuWriteOnly
    });

    fixed (Vertex* pointer = vertices)
    {
        vertexBuffer.Upload(0, new()
        {
            Pointer = (nint)pointer,
            SizeInBytes = sizeInBytes
        });
    }
}

InputLayout inputLayout = new();
inputLayout.Add(new()
{
    Format = ElementFormat.Float3,
    Semantic = ElementSemantic.Position
});
inputLayout.Add(new()
{
    Format = ElementFormat.Float4,
    Semantic = ElementSemantic.Color
});

Shader vertexShader = context.CreateShader(ZenithCompiler.CompileFromSource(context.GraphicsApi, ShaderSource, "MainVS"));
Shader fragmentShader = context.CreateShader(ZenithCompiler.CompileFromSource(context.GraphicsApi, ShaderSource, "MainFS"));

GraphicsPipeline pipeline = context.CreateGraphicsPipeline(new()
{
    VertexShader = vertexShader,
    FragmentShader = fragmentShader,
    InputLayouts = [inputLayout],
    PrimitiveTopology = PrimitiveTopology.TriangleList,
    AttachmentFormats = new()
    {
        ColorFormats = [swapChain.Desc.Format],
        SampleCount = SampleCount.Count1
    },
    RenderState = new()
    {
        Rasterizer = RasterizerState.CullNone(),
        DepthStencil = DepthStencilState.DepthNone(),
        Blend = BlendState.Opaque()
    }
});

fragmentShader.Dispose();
vertexShader.Dispose();

window.Render += _ =>
{
    if (width is 0 || height is 0)
    {
        return;
    }

    CommandBuffer commandBuffer = context.GraphicsQueue.CommandBuffer();

    commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.Undefined, TextureLayout.ColorAttachment);
    commandBuffer.BeginRenderPass([ColorAttachment.Clear(swapChain.Drawable, new(0.04f, 0.052f, 0.075f, 1.0f))], null);

    commandBuffer.SetPipeline(pipeline);
    commandBuffer.SetVertexBuffer(vertexBuffer, 0, 0);
    commandBuffer.Draw(3, 1, 0, 0);

    commandBuffer.EndRenderPass();
    commandBuffer.Transition(swapChain.Drawable, default, TextureLayout.ColorAttachment, TextureLayout.Present);

    commandBuffer.Submit().Wait();

    swapChain.Present();
};

window.FramebufferResize += _ =>
{
    width = (uint)window.FramebufferSize.X;
    height = (uint)window.FramebufferSize.Y;

    if (width is not 0 && height is not 0)
    {
        swapChain.Resize(width, height);
    }
};

window.Run();

context.WaitIdle();
pipeline.Dispose();
vertexBuffer.Dispose();
swapChain.Dispose();
window.Dispose();
context.Dispose();

[StructLayout(LayoutKind.Explicit, Size = 28)]
file readonly struct Vertex(Vector3 position, Vector4 color)
{
    [FieldOffset(0)]
    public readonly Vector3 Position = position;

    [FieldOffset(12)]
    public readonly Vector4 Color = color;
}
```

<h2 id="how-it-works">
    <resource key="guides.gettingStarted.quickstart.walkthrough.title"></resource>
</h2>
<ul>
    <li>
        <resource key="guides.gettingStarted.quickstart.walkthrough.context">
            <slot name="graphicsContext"><a class="xref" href="xref:Zenith.NET.GraphicsContext"><code>GraphicsContext</code></a></slot>
            <slot name="validationMessage"><a class="xref" href="xref:Zenith.NET.GraphicsContext.ValidationMessage"><code>ValidationMessage</code></a></slot>
            <slot name="surface"><a class="xref" href="xref:Zenith.NET.Surface"><code>Surface</code></a></slot>
            <slot name="swapChain"><a class="xref" href="xref:Zenith.NET.SwapChain"><code>SwapChain</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.gettingStarted.quickstart.walkthrough.pipeline">
            <slot name="compileFromSource"><a class="xref" href="xref:Zenith.NET.ZenithCompiler.CompileFromSource(Zenith.NET.GraphicsApi,System.String,System.String,System.Collections.Generic.Dictionary{System.String,System.String},System.String[])"><code>ZenithCompiler.CompileFromSource</code></a></slot>
            <slot name="graphicsPipeline"><a class="xref" href="xref:Zenith.NET.GraphicsPipeline"><code>GraphicsPipeline</code></a></slot>
            <slot name="shader"><a class="xref" href="xref:Zenith.NET.Shader"><code>Shader</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.gettingStarted.quickstart.walkthrough.frame">
            <slot name="commandBuffer"><a class="xref" href="xref:Zenith.NET.CommandBuffer"><code>CommandBuffer</code></a></slot>
            <slot name="drawable"><a class="xref" href="xref:Zenith.NET.SwapChain.Drawable"><code>SwapChain.Drawable</code></a></slot>
            <slot name="colorAttachment"><a class="xref" href="xref:Zenith.NET.TextureLayout.ColorAttachment"><code>TextureLayout.ColorAttachment</code></a></slot>
            <slot name="present"><a class="xref" href="xref:Zenith.NET.TextureLayout.Present"><code>TextureLayout.Present</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.gettingStarted.quickstart.walkthrough.cleanup">
            <slot name="waitIdle"><a class="xref" href="xref:Zenith.NET.GraphicsContext.WaitIdle"><code>GraphicsContext.WaitIdle</code></a></slot>
            <slot name="resize"><a class="xref" href="xref:Zenith.NET.SwapChain.Resize(System.UInt32,System.UInt32)"><code>SwapChain.Resize</code></a></slot>
        </resource>
    </li>
</ul>

<h2 id="next-steps">
    <resource key="guides.gettingStarted.quickstart.nextSteps.title"></resource>
</h2>
<ul>
    <li>
        <resource key="guides.gettingStarted.quickstart.nextSteps.core">
            <slot name="link"><a href="~/guides/core/context-and-queues.md"><resource key="guides.core.context.title"></resource></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.gettingStarted.quickstart.nextSteps.views">
            <slot name="link"><a href="~/guides/views/architecture.md"><resource key="guides.views.title"></resource></a></slot>
            <slot name="zenithView"><a class="xref" href="xref:Zenith.NET.Views.IZenithView"><code>IZenithView</code></a></slot>
        </resource>
    </li>
    <li>
        <resource key="guides.gettingStarted.quickstart.nextSteps.samples">
            <slot name="link"><a href="~/samples/index.md"><resource key="samples.title"></resource></a></slot>
        </resource>
    </li>
</ul>
