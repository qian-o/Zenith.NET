using SkiaSharp;

namespace InkCanvas.Models;

internal class CanvasViewport
{
    private const float MinZoom = 0.1f;
    private const float MaxZoom = 8.0f;

    private float viewportWidth;
    private float viewportHeight;
    private SKPoint targetPan;
    private float targetZoom = 1.0f;

    public CanvasViewport(float width, float height)
    {
        SetViewportSize(width, height);
    }

    public SKPoint Pan { get; private set; }

    public float Zoom { get; private set; } = 1.0f;

    public bool CanZoomOut => targetZoom > (MinZoom + 0.001f);

    public bool CanZoomIn => targetZoom < (MaxZoom - 0.001f);

    public void SetViewportSize(float width, float height)
    {
        viewportWidth = MathF.Max(1.0f, width);
        viewportHeight = MathF.Max(1.0f, height);
    }

    public void Update(double deltaSeconds)
    {
        float zoomDelta = targetZoom - Zoom;
        float panDeltaX = targetPan.X - Pan.X;
        float panDeltaY = targetPan.Y - Pan.Y;
        if (MathF.Abs(zoomDelta) < 0.0004f && MathF.Abs(panDeltaX) < 0.05f && MathF.Abs(panDeltaY) < 0.05f)
        {
            Zoom = targetZoom;
            Pan = targetPan;

            return;
        }

        float blend = 1.0f - MathF.Exp(-20.0f * (float)Math.Clamp(deltaSeconds, 0.0, 0.1));
        Zoom += zoomDelta * blend;
        Pan = new(Pan.X + (panDeltaX * blend), Pan.Y + (panDeltaY * blend));
    }

    public SKPoint ScreenToWorld(SKPoint screen)
    {
        return new((screen.X - Pan.X) / Zoom, (screen.Y - Pan.Y) / Zoom);
    }

    public SKPoint WorldToScreen(SKPoint world)
    {
        return new((world.X * Zoom) + Pan.X, (world.Y * Zoom) + Pan.Y);
    }

    public SKRect WorldToScreen(SKRect worldRect)
    {
        return new((worldRect.Left * Zoom) + Pan.X, (worldRect.Top * Zoom) + Pan.Y, (worldRect.Right * Zoom) + Pan.X, (worldRect.Bottom * Zoom) + Pan.Y);
    }

    public SKRect GetVisibleWorldBounds()
    {
        return new(-Pan.X / Zoom, -Pan.Y / Zoom, (viewportWidth - Pan.X) / Zoom, (viewportHeight - Pan.Y) / Zoom);
    }

    public void ZoomAt(SKPoint screenPivot, float factor)
    {
        float nextZoom = Math.Clamp(targetZoom * factor, MinZoom, MaxZoom);
        if (MathF.Abs(nextZoom - targetZoom) < 0.0001f)
        {
            return;
        }

        SKPoint worldPivot = new((screenPivot.X - targetPan.X) / targetZoom, (screenPivot.Y - targetPan.Y) / targetZoom);
        targetZoom = nextZoom;
        targetPan = new(screenPivot.X - (worldPivot.X * targetZoom), screenPivot.Y - (worldPivot.Y * targetZoom));
    }

    public void StepZoom(float factor)
    {
        ZoomAt(new(viewportWidth * 0.5f, viewportHeight * 0.5f), factor);
    }

    public void PanBy(SKPoint screenDelta)
    {
        Pan = new(Pan.X + screenDelta.X, Pan.Y + screenDelta.Y);
        targetPan = new(targetPan.X + screenDelta.X, targetPan.Y + screenDelta.Y);
    }

    public void Reset()
    {
        targetPan = SKPoint.Empty;
        targetZoom = 1.0f;
    }

    public void FitBounds(SKRect worldBounds)
    {
        const float Padding = 104.0f;

        if (worldBounds.IsEmpty)
        {
            Reset();

            return;
        }

        float availableWidth = MathF.Max(64.0f, viewportWidth - (Padding * 2.0f));
        float availableHeight = MathF.Max(64.0f, viewportHeight - (Padding * 2.0f));
        float contentWidth = MathF.Max(1.0f, worldBounds.Width);
        float contentHeight = MathF.Max(1.0f, worldBounds.Height);

        targetZoom = Math.Clamp(MathF.Min(availableWidth / contentWidth, availableHeight / contentHeight), 0.15f, 2.0f);
        targetPan = new((viewportWidth * 0.5f) - (worldBounds.MidX * targetZoom), (viewportHeight * 0.5f) - (worldBounds.MidY * targetZoom));
    }
}
