using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class EraserSession : DisposableObject
{
    private readonly SKPathBuilder pathBuilder = new();
    private readonly SKPaint geometryPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round
    };

    private bool hasErasedAny;

    public bool IsActive { get; private set; }

    public bool IsRightButton { get; private set; }

    public bool Begin(CanvasDocument document, SKPoint worldPoint, float radius, EraserMode mode, bool isRightButton)
    {
        document.BeginEdit();

        IsActive = true;
        IsRightButton = isRightButton;
        hasErasedAny = false;

        pathBuilder.Reset();
        pathBuilder.MoveTo(worldPoint);
        pathBuilder.LineTo(worldPoint);

        return ApplyStep(document, worldPoint, radius, mode);
    }

    public bool Continue(CanvasDocument document, SKPoint worldPoint, float radius, EraserMode mode)
    {
        if (!IsActive)
        {
            return false;
        }

        pathBuilder.LineTo(worldPoint);

        return ApplyStep(document, worldPoint, radius, mode);
    }

    public void End(CanvasDocument document)
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        IsRightButton = false;
        pathBuilder.Reset();

        document.EndEdit(hasErasedAny);
        hasErasedAny = false;
    }

    protected override void Destroy()
    {
        geometryPaint?.Dispose();
        pathBuilder?.Dispose();
    }

    private bool ApplyStep(CanvasDocument document, SKPoint currentWorld, float radius, EraserMode mode)
    {
        using SKPath centerline = pathBuilder.Detach();

        if (IsActive)
        {
            pathBuilder.MoveTo(currentWorld);
        }

        geometryPaint.StrokeWidth = radius * 2.0f;

        using SKPath? eraserPath = geometryPaint.GetFillPath(centerline);
        if (eraserPath?.IsEmpty != false)
        {
            return false;
        }

        if (!document.Erase(eraserPath, mode))
        {
            return false;
        }

        hasErasedAny = true;

        return true;
    }
}
