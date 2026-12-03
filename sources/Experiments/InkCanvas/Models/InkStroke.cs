using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class InkStroke : DisposableObject
{
    private int referenceCount = 1;

    public InkStroke(SKPath path, SKColor color, SKPath? interiorPath = null, byte interiorAlpha = 0)
    {
        Path = path;
        InteriorPath = interiorPath;
        Color = color;
        InteriorAlpha = interiorAlpha;

        SKRect tightBounds = path.IsEmpty ? SKRect.Empty : path.TightBounds;

        if (interiorPath is not null && !interiorPath.IsEmpty)
        {
            SKRect interiorBounds = interiorPath.TightBounds;
            tightBounds = tightBounds.IsEmpty ? interiorBounds : SKRect.Union(tightBounds, interiorBounds);
        }

        Bounds = tightBounds;
        PointCount = path.PointCount + (interiorPath?.PointCount ?? 0);
    }

    public SKPath Path { get; }

    public SKPath? InteriorPath { get; }

    public SKColor Color { get; }

    public byte InteriorAlpha { get; }

    public SKRect Bounds { get; }

    public int PointCount { get; }

    public bool IsEmpty => Path.IsEmpty && (InteriorPath is null || InteriorPath.IsEmpty);

    public void AddReference()
    {
        Interlocked.Increment(ref referenceCount);
    }

    public void RemoveReference()
    {
        if (Interlocked.Decrement(ref referenceCount) is 0)
        {
            Dispose();
        }
    }

    public void Draw(SKCanvas canvas, SKPaint fillPaint)
    {
        if (InteriorPath is not null && !InteriorPath.IsEmpty && InteriorAlpha > 0)
        {
            fillPaint.Color = Color.WithAlpha(InteriorAlpha);
            canvas.DrawPath(InteriorPath, fillPaint);
        }

        if (!Path.IsEmpty)
        {
            fillPaint.Color = Color;
            canvas.DrawPath(Path, fillPaint);
        }
    }

    public void DrawHighlight(SKCanvas canvas, SKColor highlightColor, float strokeWidth, SKPaint strokePaint)
    {
        strokePaint.Color = highlightColor;
        strokePaint.StrokeWidth = strokeWidth;
        strokePaint.StrokeCap = SKStrokeCap.Round;
        strokePaint.StrokeJoin = SKStrokeJoin.Round;

        if (!Path.IsEmpty)
        {
            canvas.DrawPath(Path, strokePaint);
        }
        else if (InteriorPath is not null && !InteriorPath.IsEmpty)
        {
            canvas.DrawPath(InteriorPath, strokePaint);
        }
    }

    public bool HitTest(SKPoint worldPoint, float tolerance)
    {
        if (IsEmpty || !SKRect.Inflate(Bounds, tolerance, tolerance).Contains(worldPoint.X, worldPoint.Y))
        {
            return false;
        }

        if (Path.Contains(worldPoint.X, worldPoint.Y) || (InteriorPath is not null && InteriorPath.Contains(worldPoint.X, worldPoint.Y)))
        {
            return true;
        }

        if (tolerance <= 0.5f)
        {
            return false;
        }

        using SKPathBuilder probeBuilder = new();
        probeBuilder.AddCircle(worldPoint.X, worldPoint.Y, tolerance);

        using SKPath probe = probeBuilder.Detach();

        return IntersectsPath(probe, probe.Bounds);
    }

    public bool IntersectsRect(SKRect worldRect)
    {
        if (IsEmpty || !Bounds.IntersectsWith(worldRect))
        {
            return false;
        }

        if (worldRect.Contains(Bounds))
        {
            return true;
        }

        using SKPathBuilder probeBuilder = new();
        probeBuilder.AddRect(worldRect, SKPathDirection.Clockwise);

        using SKPath probe = probeBuilder.Detach();

        return IntersectsPath(probe, worldRect);
    }

    public bool IntersectsPath(SKPath probe, SKRect probeBounds)
    {
        if (IsEmpty || !Bounds.IntersectsWith(probeBounds))
        {
            return false;
        }

        if (!Path.IsEmpty)
        {
            using SKPath? overlap = Path.Op(probe, SKPathOp.Intersect);
            if (overlap is not null && !overlap.IsEmpty)
            {
                return true;
            }
        }

        if (InteriorPath is not null && !InteriorPath.IsEmpty)
        {
            using SKPath? interiorOverlap = InteriorPath.Op(probe, SKPathOp.Intersect);
            if (interiorOverlap is not null && !interiorOverlap.IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    public InkStroke CreateTranslated(SKPoint delta)
    {
        return CreateTransformed(SKMatrix.CreateTranslation(delta.X, delta.Y));
    }

    public InkStroke CreateTransformed(SKMatrix matrix)
    {
        SKPath transformedPath = TransformPath(Path, matrix);
        SKPath? transformedInterior = InteriorPath is not null ? TransformPath(InteriorPath, matrix) : null;

        return new(transformedPath, Color, transformedInterior, InteriorAlpha);
    }

    public InkStroke CreateRecolored(SKColor newBaseColor)
    {
        SKPath clonedPath = new(Path);
        SKPath? clonedInterior = InteriorPath is not null ? new(InteriorPath) : null;

        return new(clonedPath, newBaseColor.WithAlpha(Color.Alpha), clonedInterior, InteriorAlpha);
    }

    public bool TryErase(SKPath eraser, SKRect eraserBounds, out InkStroke? remaining)
    {
        if (IsEmpty || !Bounds.IntersectsWith(eraserBounds))
        {
            remaining = null;

            return false;
        }

        bool pathChanged = false;
        SKPath? carvedPath = null;

        if (!Path.IsEmpty)
        {
            using SKPath? overlap = Path.Op(eraser, SKPathOp.Intersect);
            if (overlap is not null && !overlap.IsEmpty)
            {
                carvedPath = Path.Op(eraser, SKPathOp.Difference);
                pathChanged = true;
            }
        }

        bool interiorChanged = false;
        SKPath? carvedInterior = null;

        if (InteriorPath is not null && !InteriorPath.IsEmpty)
        {
            using SKPath? interiorOverlap = InteriorPath.Op(eraser, SKPathOp.Intersect);
            if (interiorOverlap is not null && !interiorOverlap.IsEmpty)
            {
                carvedInterior = InteriorPath.Op(eraser, SKPathOp.Difference);
                interiorChanged = true;
            }
        }

        if (!pathChanged && !interiorChanged)
        {
            carvedPath?.Dispose();
            carvedInterior?.Dispose();
            remaining = null;

            return false;
        }

        SKPath finalPath;
        if (pathChanged)
        {
            finalPath = carvedPath ?? new();
        }
        else
        {
            finalPath = new(Path);
        }

        SKPath? finalInterior;
        if (InteriorPath is null)
        {
            finalInterior = null;
        }
        else if (interiorChanged)
        {
            if (carvedInterior is not null && !carvedInterior.IsEmpty)
            {
                finalInterior = carvedInterior;
            }
            else
            {
                carvedInterior?.Dispose();
                finalInterior = null;
            }
        }
        else
        {
            finalInterior = new(InteriorPath);
        }

        if (finalPath.IsEmpty && (finalInterior is null || finalInterior.IsEmpty))
        {
            finalInterior?.Dispose();
            finalPath.Dispose();
            remaining = null;

            return true;
        }

        remaining = new(finalPath, Color, finalInterior, finalInterior is null ? (byte)0 : InteriorAlpha);

        return true;
    }

    protected override void Destroy()
    {
        InteriorPath?.Dispose();
        Path?.Dispose();
    }

    private static SKPath TransformPath(SKPath source, SKMatrix matrix)
    {
        using SKPathBuilder builder = new();
        builder.AddPath(source, in matrix, SKPathAddMode.Append);

        return builder.Detach();
    }
}
