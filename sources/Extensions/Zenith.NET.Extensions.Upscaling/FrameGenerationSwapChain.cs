using System.Diagnostics;

namespace Zenith.NET.Extensions.Upscaling;

public class FrameGenerationSwapChain : GraphicsResource
{
    private const double ResizeCooldownInSeconds = 0.1;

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

    public void Present(params ReadOnlySpan<Submission> waits)
    {
        Texture color = Drawable;

        FlushPendingPresent();

        if (waits.IsEmpty)
        {
            Context.WaitIdle();
        }

        Copy(color, waits);
        swapChain.Present();

        pacer.Next(false);
        hasPendingReset = true;
    }

    public void Present(FrameGenerationSwapChainArgs args, params ReadOnlySpan<Submission> waits)
    {
        if (cooldown.IsRunning && cooldown.Elapsed.TotalSeconds < ResizeCooldownInSeconds)
        {
            Present(waits);

            return;
        }

        cooldown.Reset();

        Texture color = Drawable;

        if (Ensure(args.Depth.Desc.Width, args.Depth.Desc.Height) || hasPendingReset)
        {
            args.Reset = true;
            hasPendingReset = false;
        }

        if (waits.IsEmpty)
        {
            FlushPendingPresent();
            Context.WaitIdle();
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

        Submission wait = commandBuffer.Submit(waits);

        FlushPendingPresent();

        Copy(args.Reset ? color : frameGeneration.Output, wait);
        swapChain.Present();

        pacer.Next(!args.Reset);

        if (!args.Reset)
        {
            Copy(color);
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

    private void Copy(Texture src, params ReadOnlySpan<Submission> waits)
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

        frameGeneration?.Dispose();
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
        if (frameGeneration is not null || drawable is not null)
        {
            Context.WaitIdle();
        }

        frameGeneration?.Dispose();
        frameGeneration = null;

        drawable?.Dispose();
        drawable = null;

        pacer?.Reset();
        hasPendingPresent = false;
        hasPendingReset = true;
    }

    private class Pacer(bool isVerticalSyncEnabled)
    {
        private const double MinIntervalInSeconds = 0.001;
        private const double MaxIntervalInSeconds = 0.1;
        private const double VSyncMarginInSeconds = 0.0005;
        private const int SleepMarginInMilliseconds = 16;

        private readonly Stopwatch stopwatch = new();

        private double intervalInSeconds;
        private double delayInSeconds;

        public void Next(bool interpolated)
        {
            if (!interpolated || !stopwatch.IsRunning)
            {
                stopwatch.Restart();
                intervalInSeconds = 0.0;
                delayInSeconds = 0.0;

                return;
            }

            double elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
            stopwatch.Restart();

            if (elapsedSeconds > MaxIntervalInSeconds)
            {
                intervalInSeconds = 0.0;
                delayInSeconds = 0.0;

                return;
            }

            elapsedSeconds = Math.Max(elapsedSeconds, MinIntervalInSeconds);
            intervalInSeconds = intervalInSeconds is 0.0 ? elapsedSeconds : double.Lerp(intervalInSeconds, elapsedSeconds, 0.25);
            delayInSeconds = Math.Max((intervalInSeconds * 0.5) - (isVerticalSyncEnabled ? VSyncMarginInSeconds : 0.0), 0.0);
        }

        public void Wait()
        {
            if (!stopwatch.IsRunning || delayInSeconds <= 0.0)
            {
                return;
            }

            int sleepMilliseconds = (int)((delayInSeconds - stopwatch.Elapsed.TotalSeconds) * 1000.0) - SleepMarginInMilliseconds;
            if (sleepMilliseconds > 0)
            {
                Thread.Sleep(sleepMilliseconds);
            }

            SpinWait spinWait = new();
            while (stopwatch.Elapsed.TotalSeconds < delayInSeconds)
            {
                spinWait.SpinOnce(-1);
            }
        }

        public void Reset()
        {
            stopwatch.Reset();
            intervalInSeconds = 0.0;
            delayInSeconds = 0.0;
        }
    }
}
