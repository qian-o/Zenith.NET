using System.Runtime.InteropServices;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class EraserSession : DisposableObject
{
    private readonly List<SKPoint> pendingPoints = [];
    private readonly SKPathBuilder pathBuilder = new();
    private readonly SKPaint geometryPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round
    };

    private SKPoint anchorPoint;
    private SKPoint lastRawPoint;
    private float activeRadius;
    private EraserMode activeMode;
    private bool hasErasedAny;

    public bool IsActive { get; private set; }

    public bool Begin(CanvasDocument document, SKPoint worldPoint, float radius, EraserMode mode)
    {
        document.BeginEdit();

        IsActive = true;
        hasErasedAny = false;
        anchorPoint = worldPoint;
        lastRawPoint = worldPoint;
        activeRadius = radius;
        activeMode = mode;

        pendingPoints.Clear();
        pendingPoints.Add(worldPoint);

        return Flush(document);
    }

    public void Continue(SKPoint worldPoint, float radius, EraserMode mode)
    {
        if (!IsActive)
        {
            return;
        }

        activeRadius = radius;
        activeMode = mode;
        lastRawPoint = worldPoint;

        SKPoint reference = pendingPoints.Count > 0 ? pendingPoints[^1] : anchorPoint;
        float dx = worldPoint.X - reference.X;
        float dy = worldPoint.Y - reference.Y;
        float minStep = MathF.Max(0.35f, radius * 0.06f);
        if (((dx * dx) + (dy * dy)) < (minStep * minStep))
        {
            return;
        }

        if (pendingPoints.Count is 0)
        {
            pendingPoints.Add(anchorPoint);
        }

        pendingPoints.Add(worldPoint);
    }

    public bool Flush(CanvasDocument document)
    {
        if (!IsActive || pendingPoints.Count is 0)
        {
            return false;
        }

        ReadOnlySpan<SKPoint> sweepPoints = CollectionsMarshal.AsSpan(pendingPoints);
        SKRect sweepBounds = ComputeSweepBounds(sweepPoints, activeRadius + 1.0f);
        anchorPoint = sweepPoints[^1];

        bool changed = document.Erase(sweepPoints, sweepBounds, activeRadius, activeMode, this);

        pendingPoints.Clear();

        if (changed)
        {
            hasErasedAny = true;
        }

        return changed;
    }

    public bool End(CanvasDocument document)
    {
        if (!IsActive)
        {
            return false;
        }

        SKPoint lastQueued = pendingPoints.Count > 0 ? pendingPoints[^1] : anchorPoint;
        if (lastRawPoint != lastQueued)
        {
            if (pendingPoints.Count is 0)
            {
                pendingPoints.Add(anchorPoint);
            }

            pendingPoints.Add(lastRawPoint);
        }

        bool changed = Flush(document);

        IsActive = false;
        pendingPoints.Clear();
        pathBuilder.Reset();

        document.EndEdit(hasErasedAny);
        hasErasedAny = false;

        return changed;
    }

    internal SKPath? BuildEraserPath(ReadOnlySpan<SKPoint> sweepPoints, float radius)
    {
        pathBuilder.Reset();

        if (sweepPoints.Length is 1)
        {
            pathBuilder.AddCircle(sweepPoints[0].X, sweepPoints[0].Y, radius);

            return pathBuilder.Detach();
        }

        pathBuilder.MoveTo(sweepPoints[0]);
        for (int i = 1; i < sweepPoints.Length; i++)
        {
            pathBuilder.LineTo(sweepPoints[i]);
        }

        using SKPath centerline = pathBuilder.Detach();
        geometryPaint.StrokeWidth = radius * 2.0f;

        return geometryPaint.GetFillPath(centerline);
    }

    protected override void Destroy()
    {
        geometryPaint?.Dispose();
        pathBuilder?.Dispose();
    }

    private static SKRect ComputeSweepBounds(ReadOnlySpan<SKPoint> points, float padding)
    {
        float minX = points[0].X;
        float minY = points[0].Y;
        float maxX = minX;
        float maxY = minY;

        for (int i = 1; i < points.Length; i++)
        {
            SKPoint point = points[i];
            minX = MathF.Min(minX, point.X);
            minY = MathF.Min(minY, point.Y);
            maxX = MathF.Max(maxX, point.X);
            maxY = MathF.Max(maxY, point.Y);
        }

        return new(minX - padding, minY - padding, maxX + padding, maxY + padding);
    }
}
