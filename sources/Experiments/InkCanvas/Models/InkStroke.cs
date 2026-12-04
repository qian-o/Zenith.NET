using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class InkStroke : DisposableObject
{
    private int referenceCount = 1;
    private SKPath? cachedOutline;

    public InkStroke(SKPath path,
                     SKColor color,
                     float strokeWidth,
                     int sizeIndex,
                     bool canFill = false,
                     bool isFilled = false,
                     bool isHighlighter = false,
                     bool isArrow = false,
                     SKPath? auxPath = null)
    {
        Path = path;
        AuxPath = auxPath;
        Color = color;
        StrokeWidth = strokeWidth;
        SizeIndex = sizeIndex;
        CanFill = canFill;
        IsFilled = canFill && isFilled;
        IsHighlighter = isHighlighter;
        IsArrow = strokeWidth > 0.0f && isArrow && path.PointCount >= 2;

        CoreBounds = ComputeCoreBounds(path, auxPath, strokeWidth);
        Bounds = ComputeBounds(path, auxPath, strokeWidth, IsArrow);
    }

    public SKPath Path { get; }

    public SKPath? AuxPath { get; }

    public SKColor Color { get; }

    public float StrokeWidth { get; }

    public int SizeIndex { get; }

    public bool CanFill { get; }

    public bool IsFilled { get; }

    public bool IsHighlighter { get; }

    public bool IsArrow { get; }

    public SKRect CoreBounds { get; }

    public SKRect Bounds { get; }

    public bool IsEmpty => Path.IsEmpty && (AuxPath?.IsEmpty != false);

    public bool CanResize => StrokeWidth > 0.0f;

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

    public SKRect GetTransformedBounds(SKMatrix matrix)
    {
        if (IsEmpty)
        {
            return SKRect.Empty;
        }

        if (StrokeWidth <= 0.0f)
        {
            return MapAxisAlignedRect(Bounds, matrix);
        }

        if (IsArrow)
        {
            SKPoint start = matrix.MapPoint(Path.GetPoint(0));
            SKPoint end = matrix.MapPoint(Path.GetPoint(1));

            return ComputeArrowBounds(start, end, StrokeWidth);
        }

        SKRect transformedCore = MapAxisAlignedRect(CoreBounds, matrix);
        float half = StrokeWidth * 0.5f;

        return SKRect.Inflate(transformedCore, half, half);
    }

    public bool HitTest(SKPoint worldPoint, float tolerance)
    {
        if (IsEmpty || !SKRect.Inflate(Bounds, tolerance, tolerance).Contains(worldPoint.X, worldPoint.Y))
        {
            return false;
        }

        SKPath outline = GetOutlinePath();
        SKPath? interior = GetInteriorPath();

        if (outline.Contains(worldPoint.X, worldPoint.Y) || (interior?.Contains(worldPoint.X, worldPoint.Y) == true))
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

        SKPath outline = GetOutlinePath();
        if (!outline.IsEmpty)
        {
            using SKPath? overlap = outline.Op(probe, SKPathOp.Intersect);
            if (overlap?.IsEmpty == false)
            {
                return true;
            }
        }

        SKPath? interior = GetInteriorPath();
        if (interior?.IsEmpty == false)
        {
            using SKPath? interiorOverlap = interior.Op(probe, SKPathOp.Intersect);
            if (interiorOverlap?.IsEmpty == false)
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
        SKPath? transformedAux = AuxPath is not null ? TransformPath(AuxPath, matrix) : null;

        return new(transformedPath, Color, StrokeWidth, SizeIndex, CanFill, IsFilled, IsHighlighter, IsArrow, transformedAux);
    }

    public InkStroke CreateRecolored(SKColor newBaseColor)
    {
        SKPath clonedPath = new(Path);
        SKPath? clonedAux = AuxPath is not null ? new(AuxPath) : null;

        return new(clonedPath, newBaseColor.WithAlpha(Color.Alpha), StrokeWidth, SizeIndex, CanFill, IsFilled, IsHighlighter, IsArrow, clonedAux);
    }

    public InkStroke? CreateResized(int newSizeIndex)
    {
        if (StrokeWidth <= 0.0f)
        {
            return null;
        }

        float newWidth = BrushSettings.GetPresetWidth(ToolKind.Pen, newSizeIndex);
        SKPath clonedPath = new(Path);
        SKPath? clonedAux = AuxPath is not null ? new(AuxPath) : null;

        return new(clonedPath, Color, newWidth, newSizeIndex, CanFill, IsFilled, IsHighlighter, IsArrow, clonedAux);
    }

    public InkStroke? CreateFillUpdated(bool isFilled)
    {
        if (!CanFill || IsFilled == isFilled)
        {
            return null;
        }

        SKPath clonedPath = new(Path);
        SKPath? clonedAux = AuxPath is not null ? new(AuxPath) : null;

        return new(clonedPath, Color, StrokeWidth, SizeIndex, CanFill, isFilled, IsHighlighter, IsArrow, clonedAux);
    }

    public bool TryErase(SKPath eraser, SKRect eraserBounds, out InkStroke? remaining)
    {
        if (IsEmpty || !Bounds.IntersectsWith(eraserBounds))
        {
            remaining = null;

            return false;
        }

        SKPath outline = GetOutlinePath();
        SKPath? interior = GetInteriorPath();

        bool pathChanged = false;
        SKPath? carvedPath = null;

        if (!outline.IsEmpty)
        {
            using SKPath? overlap = outline.Op(eraser, SKPathOp.Intersect);
            if (overlap?.IsEmpty == false)
            {
                carvedPath = outline.Op(eraser, SKPathOp.Difference);
                pathChanged = true;
            }
        }

        bool interiorChanged = false;
        SKPath? carvedInterior = null;

        if (interior?.IsEmpty == false)
        {
            using SKPath? interiorOverlap = interior.Op(eraser, SKPathOp.Intersect);
            if (interiorOverlap?.IsEmpty == false)
            {
                carvedInterior = interior.Op(eraser, SKPathOp.Difference);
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
            finalPath = SimplifyPath(carvedPath ?? new());
        }
        else
        {
            finalPath = new(outline);
        }

        SKPath? finalInterior;
        if (interior is null)
        {
            finalInterior = null;
        }
        else if (interiorChanged)
        {
            if (carvedInterior?.IsEmpty == false)
            {
                finalInterior = SimplifyPath(carvedInterior);
            }
            else
            {
                carvedInterior?.Dispose();
                finalInterior = null;
            }
        }
        else
        {
            finalInterior = new(interior);
        }

        if (finalPath.IsEmpty && (finalInterior?.IsEmpty != false))
        {
            finalInterior?.Dispose();
            finalPath.Dispose();
            remaining = null;

            return true;
        }

        remaining = new(finalPath, Color, strokeWidth: 0.0f, SizeIndex, canFill: false, isFilled: false, IsHighlighter, isArrow: false, finalInterior);

        return true;
    }

    protected override void Destroy()
    {
        cachedOutline?.Dispose();
        cachedOutline = null;
        AuxPath?.Dispose();
        Path?.Dispose();
    }

    private SKPath GetOutlinePath()
    {
        if (StrokeWidth <= 0.0f)
        {
            return Path;
        }

        if (cachedOutline is not null)
        {
            return cachedOutline;
        }

        SKPath outline;

        if (IsArrow)
        {
            SKPoint start = Path.GetPoint(0);
            SKPoint end = Path.GetPoint(1);

            if (TryComputeArrowGeometry(start, end, StrokeWidth, out SKPoint shaftEnd, out SKPoint leftWing, out SKPoint rightWing))
            {
                using SKPathBuilder shaftBuilder = new();
                shaftBuilder.MoveTo(start);
                shaftBuilder.LineTo(shaftEnd);

                using SKPath shaftCenter = shaftBuilder.Detach();
                using SKPaint paint = new()
                {
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = StrokeWidth,
                    StrokeCap = SKStrokeCap.Round,
                    StrokeJoin = SKStrokeJoin.Round
                };

                using SKPath shaftOutline = paint.GetFillPath(shaftCenter) ?? new();

                using SKPathBuilder headBuilder = new();
                headBuilder.MoveTo(end);
                headBuilder.LineTo(leftWing);
                headBuilder.LineTo(rightWing);
                headBuilder.Close();

                using SKPath headPath = headBuilder.Detach();
                outline = SimplifyPath(shaftOutline.Op(headPath, SKPathOp.Union) ?? new(headPath));
            }
            else
            {
                outline = new();
            }
        }
        else if (Path.PointCount is 1)
        {
            SKPoint point = Path.GetPoint(0);

            using SKPathBuilder builder = new();
            builder.AddCircle(point.X, point.Y, StrokeWidth * 0.5f);
            outline = builder.Detach();
        }
        else
        {
            using SKPaint paint = new()
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = StrokeWidth,
                StrokeCap = SKStrokeCap.Round,
                StrokeJoin = SKStrokeJoin.Round
            };

            outline = SimplifyPath(paint.GetFillPath(Path) ?? new());
        }

        cachedOutline = outline;

        return cachedOutline;
    }

    private SKPath? GetInteriorPath()
    {
        if (StrokeWidth > 0.0f)
        {
            return CanFill && IsFilled ? Path : null;
        }

        return AuxPath;
    }

    public static bool TryComputeArrowGeometry(SKPoint start,
                                               SKPoint end,
                                               float strokeWidth,
                                               out SKPoint shaftEnd,
                                               out SKPoint leftWing,
                                               out SKPoint rightWing)
    {
        float dx = end.X - start.X;
        float dy = end.Y - start.Y;
        float length = MathF.Sqrt((dx * dx) + (dy * dy));
        if (length < 1.0f)
        {
            shaftEnd = end;
            leftWing = end;
            rightWing = end;

            return false;
        }

        float ux = dx / length;
        float uy = dy / length;
        float nx = -uy;
        float ny = ux;

        float headLength = MathF.Min(length * 0.52f, MathF.Max(strokeWidth * 3.8f, 14.0f));
        float headHalfWidth = MathF.Max(strokeWidth * 2.0f, 7.5f);
        SKPoint baseCenter = new(end.X - (ux * headLength), end.Y - (uy * headLength));

        shaftEnd = new(end.X - (ux * headLength * 0.85f), end.Y - (uy * headLength * 0.85f));
        leftWing = new(baseCenter.X + (nx * headHalfWidth), baseCenter.Y + (ny * headHalfWidth));
        rightWing = new(baseCenter.X - (nx * headHalfWidth), baseCenter.Y - (ny * headHalfWidth));

        return true;
    }

    public static SKPath SimplifyPath(SKPath source)
    {
        if (source.IsEmpty)
        {
            return source;
        }

        SKPath? simplified = source.Simplify();
        if (simplified?.IsEmpty == false)
        {
            source.Dispose();

            return simplified;
        }

        simplified?.Dispose();

        return source;
    }

    private static SKRect ComputeCoreBounds(SKPath path, SKPath? auxPath, float strokeWidth)
    {
        if (strokeWidth > 0.0f)
        {
            if (path.PointCount is 1)
            {
                SKPoint point = path.GetPoint(0);

                return new(point.X, point.Y, point.X, point.Y);
            }

            return path.IsEmpty ? SKRect.Empty : path.TightBounds;
        }

        return ComputeOutlineBounds(path, auxPath);
    }

    private static SKRect ComputeBounds(SKPath path, SKPath? auxPath, float strokeWidth, bool isArrow)
    {
        if (strokeWidth <= 0.0f)
        {
            return ComputeOutlineBounds(path, auxPath);
        }

        if (isArrow)
        {
            return ComputeArrowBounds(path.GetPoint(0), path.GetPoint(1), strokeWidth);
        }

        if (path.PointCount is 1)
        {
            SKPoint point = path.GetPoint(0);
            float half = strokeWidth * 0.5f;

            return new(point.X - half, point.Y - half, point.X + half, point.Y + half);
        }

        if (path.IsEmpty)
        {
            return SKRect.Empty;
        }

        float strokeHalf = strokeWidth * 0.5f;

        return SKRect.Inflate(path.TightBounds, strokeHalf, strokeHalf);
    }

    private static SKRect ComputeOutlineBounds(SKPath path, SKPath? auxPath)
    {
        SKRect tightBounds = path.IsEmpty ? SKRect.Empty : path.TightBounds;

        if (auxPath?.IsEmpty == false)
        {
            SKRect auxBounds = auxPath.TightBounds;
            if (!auxBounds.IsEmpty)
            {
                tightBounds = tightBounds.IsEmpty ? auxBounds : SKRect.Union(tightBounds, auxBounds);
            }
        }

        return tightBounds;
    }

    private static SKRect ComputeArrowBounds(SKPoint start, SKPoint end, float strokeWidth)
    {
        float half = strokeWidth * 0.5f;
        float left = MathF.Min(start.X, end.X) - half;
        float top = MathF.Min(start.Y, end.Y) - half;
        float right = MathF.Max(start.X, end.X) + half;
        float bottom = MathF.Max(start.Y, end.Y) + half;

        if (TryComputeArrowGeometry(start, end, strokeWidth, out _, out SKPoint leftWing, out SKPoint rightWing))
        {
            left = MathF.Min(left, MathF.Min(leftWing.X, rightWing.X));
            top = MathF.Min(top, MathF.Min(leftWing.Y, rightWing.Y));
            right = MathF.Max(right, MathF.Max(leftWing.X, rightWing.X));
            bottom = MathF.Max(bottom, MathF.Max(leftWing.Y, rightWing.Y));
        }

        return new(left, top, right, bottom);
    }

    private static SKRect MapAxisAlignedRect(SKRect rect, SKMatrix matrix)
    {
        SKPoint first = matrix.MapPoint(rect.Left, rect.Top);
        SKPoint second = matrix.MapPoint(rect.Right, rect.Bottom);

        return new(MathF.Min(first.X, second.X), MathF.Min(first.Y, second.Y), MathF.Max(first.X, second.X), MathF.Max(first.Y, second.Y));
    }

    private static SKPath TransformPath(SKPath source, SKMatrix matrix)
    {
        using SKPathBuilder builder = new() { FillType = source.FillType };
        builder.AddPath(source, in matrix, SKPathAddMode.Append);

        return builder.Detach();
    }
}
