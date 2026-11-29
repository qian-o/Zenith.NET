using System.Diagnostics;

namespace Zenith.NET.Extensions.Upscaling;

public class FrameGenerationSwapChain : GraphicsResource
{
    private readonly Stopwatch cooldown = new();
    private readonly SwapChain swapChain;
    private readonly Pacer pacer;

    private Texture? drawable;
    private FrameGeneration? frameGeneration;
    private bool hasPendingPresent;
    private bool hasPendingReset;

    internal FrameGenerationSwapChain(GraphicsContext context, FrameGenerationSwapChainDesc desc) : base(context)
    {
        Desc = desc;

        swapChain = context.CreateSwapChain(new()
        {
            Surface = desc.Surface,
            Format = desc.Format,
            IsVerticalSyncEnabled = desc.IsVerticalSyncEnabled,
            IsPresentQueueEnabled = true
        });

        pacer = new(desc.IsVerticalSyncEnabled);
    }

    public FrameGenerationSwapChainDesc Desc { get; private set; }

    public Texture Drawable => drawable ??= UpscalingBridge.CreateOutput(Context, Desc.Format, Desc.Surface.Width, Desc.Surface.Height);

    public void Present()
    {
        Texture color = Drawable;

        TimelineValue wait = Context.GraphicsQueue.Timeline.Signal();

        FlushPendingPresent();

        Copy(color, [wait]);
        swapChain.Present();

        pacer.Next(false);
        hasPendingReset = true;
    }

    public void Present(FrameGenerationSwapChainArgs args)
    {
        const double ResizeCooldown = 0.1;

        if (cooldown.IsRunning && cooldown.Elapsed.TotalSeconds < ResizeCooldown)
        {
            Present();

            return;
        }

        cooldown.Reset();

        Texture color = Drawable;

        if (Ensure(args.Depth.Desc.Width, args.Depth.Desc.Height) || hasPendingReset)
        {
            args.Reset = true;
            hasPendingReset = false;
        }

        CommandBuffer commandBuffer = Context.GraphicsQueue.CommandBuffer();

        frameGeneration!.Dispatch(commandBuffer, new()
        {
            Color = color,
            Depth = args.Depth,
            MotionVectors = args.MotionVectors,
            Hudless = args.Hudless,
            JitterOffset = args.JitterOffset,
            View = args.View,
            Projection = args.Projection,
            DeltaTimeInSeconds = args.DeltaTimeInSeconds,
            Reset = args.Reset
        });

        TimelineValue wait = commandBuffer.Submit();

        FlushPendingPresent();

        if (args.Reset)
        {
            Copy(color, [wait]);
            swapChain.Present();

            pacer.Next(false);
        }
        else
        {
            Copy(frameGeneration.Output, [wait]);
            swapChain.Present();

            pacer.Next(true);

            Copy(color, []);
            hasPendingPresent = true;
        }
    }

    public void Resize(uint width, uint height)
    {
        Desc = Desc with
        {
            Surface = Desc.Surface with
            {
                Width = width,
                Height = height
            }
        };

        Reset();

        swapChain.Resize(width, height);

        cooldown.Restart();
    }

    public void Refresh(Surface surface)
    {
        Desc = Desc with { Surface = surface };

        Reset();

        swapChain.Refresh(surface);

        cooldown.Reset();
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override void SetResourceName(string name)
    {
    }

    protected override void Destroy()
    {
        Reset();

        swapChain?.Dispose();
    }

    private void FlushPendingPresent()
    {
        if (!hasPendingPresent)
        {
            return;
        }

        pacer.Wait();
        swapChain.Present();

        hasPendingPresent = false;
    }

    private void Copy(Texture src, ReadOnlySpan<TimelineValue> waits)
    {
        Texture dst = swapChain.Drawable;
        CommandBuffer commandBuffer = swapChain.Queue.CommandBuffer();

        commandBuffer.Transition(src, default, TextureLayout.Sampled, TextureLayout.CopySrc);
        commandBuffer.Transition(dst, default, TextureLayout.Undefined, TextureLayout.CopyDst);
        commandBuffer.CopyTexture(src, default, default, dst, default, default, new()
        {
            Width = dst.Desc.Width,
            Height = dst.Desc.Height,
            Depth = 1
        });
        commandBuffer.Transition(src, default, TextureLayout.CopySrc, TextureLayout.Sampled);
        commandBuffer.Transition(dst, default, TextureLayout.CopyDst, TextureLayout.Present);

        commandBuffer.Submit(waits).Wait();
    }

    private bool Ensure(uint renderWidth, uint renderHeight)
    {
        if (frameGeneration is not null
            && frameGeneration.Desc.RenderWidth == renderWidth
            && frameGeneration.Desc.RenderHeight == renderHeight
            && frameGeneration.Desc.OutputWidth == Desc.Surface.Width
            && frameGeneration.Desc.OutputHeight == Desc.Surface.Height)
        {
            return false;
        }

        FlushPendingPresent();
        DestroyFrameGeneration();

        frameGeneration = Context.CreateFrameGeneration(new()
        {
            Format = Desc.Format,
            RenderWidth = renderWidth,
            RenderHeight = renderHeight,
            OutputWidth = Desc.Surface.Width,
            OutputHeight = Desc.Surface.Height
        });

        return true;
    }

    private void Reset()
    {
        DestroyFrameGeneration();
        DestroyDrawable();

        pacer?.Reset();
        hasPendingPresent = false;
        hasPendingReset = true;
    }

    private void DestroyFrameGeneration()
    {
        if (frameGeneration is null)
        {
            return;
        }

        Context.GraphicsQueue.Timeline.Signal().Wait();

        frameGeneration.Dispose();
        frameGeneration = null;
    }

    private void DestroyDrawable()
    {
        if (drawable is null)
        {
            return;
        }

        Context.GraphicsQueue.Timeline.Signal().Wait();

        drawable.Dispose();
        drawable = null;
    }

    private class Pacer(bool isVerticalSyncEnabled)
    {
        private readonly Stopwatch stopwatch = new();

        private double interval;
        private double delay;

        public void Next(bool interpolated)
        {
            const double MinInterval = 0.001;
            const double MaxInterval = 0.1;
            const double VSyncMargin = 0.0005;

            if (!interpolated || !stopwatch.IsRunning)
            {
                stopwatch.Restart();
                interval = 0.0;
                delay = 0.0;

                return;
            }

            double elapsed = stopwatch.Elapsed.TotalSeconds;
            stopwatch.Restart();

            if (elapsed > MaxInterval)
            {
                interval = 0.0;
                delay = 0.0;

                return;
            }

            elapsed = Math.Max(elapsed, MinInterval);
            interval = interval is 0.0 ? elapsed : double.Lerp(interval, elapsed, 0.25);
            delay = Math.Max((interval * 0.5) - (isVerticalSyncEnabled ? VSyncMargin : 0.0), 0.0);
        }

        public void Wait()
        {
            const int SleepMargin = 16;

            if (!stopwatch.IsRunning || delay <= 0.0)
            {
                return;
            }

            int milliseconds = (int)((delay - stopwatch.Elapsed.TotalSeconds) * 1000.0) - SleepMargin;
            if (milliseconds > 0)
            {
                Thread.Sleep(milliseconds);
            }

            SpinWait spinWait = new();
            while (stopwatch.Elapsed.TotalSeconds < delay)
            {
                spinWait.SpinOnce(-1);
            }
        }

        public void Reset()
        {
            stopwatch.Reset();
            interval = 0.0;
            delay = 0.0;
        }
    }
}
