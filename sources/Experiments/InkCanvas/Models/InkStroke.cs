using System.Diagnostics.CodeAnalysis;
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

    public bool IsEmpty => Path.IsEmpty && (AuxPath?.IsEmpty is not false);

    public bool CanResize => StrokeWidth > 0.0f;

    private float IndexHalfWidth => IsArrow ? 0.0f : StrokeWidth * 0.5f;

    private PathIndex PrimaryIndex => field ??= PathIndex.Build(IsArrow ? GetOutlinePath() : Path);

    private PathIndex AuxIndex => field ??= AuxPath is not null ? PathIndex.Build(AuxPath) : PathIndex.Empty;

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

        if (PrimaryIndex.IntersectsCircle(worldPoint, IndexHalfWidth + tolerance) || (GetPrimaryFillPath()?.Contains(worldPoint.X, worldPoint.Y) is true))
        {
            return true;
        }

        if (AuxPath?.IsEmpty is false && (AuxPath.Contains(worldPoint.X, worldPoint.Y) || AuxIndex.IntersectsCircle(worldPoint, tolerance)))
        {
            return true;
        }

        return false;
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

        SKRect expandedRect = IndexHalfWidth > 0.0f ? SKRect.Inflate(worldRect, IndexHalfWidth, IndexHalfWidth) : worldRect;
        if (PrimaryIndex.IntersectsRect(expandedRect) || (AuxPath?.IsEmpty is false && AuxIndex.IntersectsRect(worldRect)))
        {
            return true;
        }

        return HitTest(new(worldRect.MidX, worldRect.MidY), 0.0f);
    }

    public bool IntersectsEraser(ReadOnlySpan<SKPoint> sweepPoints, SKRect sweepBounds, float radius)
    {
        if (IsEmpty || sweepPoints.IsEmpty || !Bounds.IntersectsWith(sweepBounds))
        {
            return false;
        }

        SKPoint probe = sweepPoints[0];
        if (PrimaryIndex.IntersectsSweep(sweepPoints, sweepBounds, IndexHalfWidth + radius) || (GetPrimaryFillPath()?.Contains(probe.X, probe.Y) is true))
        {
            return true;
        }

        if (AuxPath?.IsEmpty is false && (AuxPath.Contains(probe.X, probe.Y) || AuxIndex.IntersectsSweep(sweepPoints, sweepBounds, radius)))
        {
            return true;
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

    public bool TryErase(SKPath eraser, SKRect eraserBounds, List<InkStroke> remainingStrokes)
    {
        SKPath outline = GetOutlinePath();
        SKPath? interior = GetInteriorPath();

        bool pathChanged = TryCarvePath(outline, eraser, eraserBounds, out SKPath? carvedPath);
        SKPath? carvedInterior = null;
        bool interiorChanged = interior is not null && TryCarvePath(interior, eraser, eraserBounds, out carvedInterior);

        if (!pathChanged && !interiorChanged)
        {
            carvedPath?.Dispose();
            carvedInterior?.Dispose();

            return false;
        }

        SKPath finalPath = pathChanged ? carvedPath! : new(outline);
        SKPath? finalInterior;
        if (interior is null)
        {
            finalInterior = null;
        }
        else if (interiorChanged)
        {
            if (carvedInterior?.IsEmpty is false)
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
            finalInterior = new(interior);
        }

        if (finalPath.IsEmpty && (finalInterior?.IsEmpty is not false))
        {
            finalInterior?.Dispose();
            finalPath.Dispose();

            return true;
        }

        if (finalInterior is null && finalPath.FillType is SKPathFillType.EvenOdd && TrySplitIslands(finalPath, out List<SKPath>? islands))
        {
            finalPath.Dispose();

            for (int i = 0; i < islands.Count; i++)
            {
                remainingStrokes.Add(new(islands[i], Color, strokeWidth: 0.0f, SizeIndex, canFill: false, isFilled: false, IsHighlighter, isArrow: false));
            }

            return true;
        }

        remainingStrokes.Add(new(finalPath, Color, strokeWidth: 0.0f, SizeIndex, canFill: false, isFilled: false, IsHighlighter, isArrow: false, finalInterior));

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
                using SKPath shaftOutline = CreateStrokedPath(shaftCenter, StrokeWidth);

                using SKPathBuilder headBuilder = new();
                headBuilder.MoveTo(end);
                headBuilder.LineTo(leftWing);
                headBuilder.LineTo(rightWing);
                headBuilder.Close();

                using SKPath headPath = headBuilder.Detach();
                cachedOutline = shaftOutline.Op(headPath, SKPathOp.Union) ?? new(headPath);
            }
            else
            {
                cachedOutline = new();
            }
        }
        else if (Path.PointCount is 1)
        {
            SKPoint point = Path.GetPoint(0);

            using SKPathBuilder builder = new();
            builder.AddCircle(point.X, point.Y, StrokeWidth * 0.5f);
            cachedOutline = builder.Detach();
        }
        else
        {
            cachedOutline = CreateStrokedPath(Path, StrokeWidth);
        }

        return cachedOutline;
    }

    private SKPath? GetPrimaryFillPath()
    {
        if (IsArrow)
        {
            return GetOutlinePath();
        }

        if (StrokeWidth <= 0.0f || (CanFill && IsFilled))
        {
            return Path;
        }

        return null;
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
        if (simplified?.IsEmpty is false)
        {
            source.Dispose();

            return simplified;
        }

        simplified?.Dispose();

        return source;
    }

    private static SKPath CreateStrokedPath(SKPath centerline, float strokeWidth)
    {
        using SKPaint paint = new()
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = strokeWidth,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round
        };

        return paint.GetFillPath(centerline) ?? new();
    }

    private static bool TryCarvePath(SKPath source, SKPath eraser, SKRect eraserBounds, [NotNullWhen(true)] out SKPath? carved)
    {
        if (source.IsEmpty || !source.Bounds.IntersectsWith(eraserBounds))
        {
            carved = null;

            return false;
        }

        if (source.FillType is SKPathFillType.EvenOdd)
        {
            List<SKRect> contourBounds = GetContourBounds(source);
            int contourCount = contourBounds.Count;
            if (contourCount is 0)
            {
                carved = null;

                return false;
            }

            Span<int> targets = contourCount <= 256 ? stackalloc int[contourCount] : new int[contourCount];
            int activeCount = 0;

            for (int i = 0; i < contourCount; i++)
            {
                if (contourBounds[i].IntersectsWith(eraserBounds))
                {
                    targets[i] = 0;
                    activeCount++;
                }
                else
                {
                    targets[i] = 1;
                }
            }

            if (activeCount is 0)
            {
                carved = null;

                return false;
            }

            if (activeCount < contourCount)
            {
                using SKPathBuilder activeBuilder = new() { FillType = SKPathFillType.EvenOdd };
                using SKPathBuilder resultBuilder = new() { FillType = SKPathFillType.EvenOdd };

                CopySelectedContours(source, targets, [activeBuilder, resultBuilder]);

                using SKPath activePath = activeBuilder.Detach();
                using SKPath? carvedActive = SubtractPath(activePath, eraser);

                if (carvedActive is null)
                {
                    carved = null;

                    return false;
                }

                if (!carvedActive.IsEmpty)
                {
                    resultBuilder.AddPath(carvedActive, SKPathAddMode.Append);
                }

                carved = resultBuilder.Detach();

                return true;
            }
        }

        carved = SubtractPath(source, eraser);

        return carved is not null;
    }

    private static SKPath? SubtractPath(SKPath source, SKPath eraser)
    {
        SKPath? carved = source.Op(eraser, SKPathOp.Difference);
        if (carved is not null)
        {
            return carved;
        }

        using SKPath? simplified = source.Simplify();

        return simplified?.Op(eraser, SKPathOp.Difference);
    }

    private static bool TrySplitIslands(SKPath source, [NotNullWhen(true)] out List<SKPath>? islands)
    {
        List<SKRect> contourBounds = GetContourBounds(source);
        int contourCount = contourBounds.Count;
        if (contourCount <= 1)
        {
            islands = null;

            return false;
        }

        Span<int> componentIds = contourCount <= 256 ? stackalloc int[contourCount] : new int[contourCount];
        componentIds.Fill(-1);

        Span<int> stack = contourCount <= 256 ? stackalloc int[contourCount] : new int[contourCount];
        int componentCount = 0;

        for (int start = 0; start < contourCount; start++)
        {
            if (componentIds[start] >= 0)
            {
                continue;
            }

            int stackTop = 0;
            stack[stackTop++] = start;
            componentIds[start] = componentCount;

            while (stackTop > 0)
            {
                int current = stack[--stackTop];
                SKRect currentBounds = contourBounds[current];

                for (int candidate = 0; candidate < contourCount; candidate++)
                {
                    if (componentIds[candidate] < 0 && currentBounds.IntersectsWith(contourBounds[candidate]))
                    {
                        componentIds[candidate] = componentCount;
                        stack[stackTop++] = candidate;
                    }
                }
            }

            componentCount++;
        }

        if (componentCount <= 1)
        {
            islands = null;

            return false;
        }

        SKPathBuilder[] builders = new SKPathBuilder[componentCount];
        islands = new(componentCount);

        try
        {
            for (int i = 0; i < componentCount; i++)
            {
                builders[i] = new() { FillType = SKPathFillType.EvenOdd };
            }

            CopySelectedContours(source, componentIds, builders);

            for (int i = 0; i < componentCount; i++)
            {
                SKPath islandPath = builders[i].Detach();
                if (!islandPath.IsEmpty)
                {
                    islands.Add(islandPath);
                }
                else
                {
                    islandPath.Dispose();
                }
            }
        }
        finally
        {
            for (int i = 0; i < builders.Length; i++)
            {
                builders[i]?.Dispose();
            }
        }

        return islands.Count > 0;
    }

    private static List<SKRect> GetContourBounds(SKPath path)
    {
        List<SKRect> bounds = [];
        Span<SKPoint> points = stackalloc SKPoint[4];

        bool hasOpenContour = false;
        float minX = 0.0f;
        float minY = 0.0f;
        float maxX = 0.0f;
        float maxY = 0.0f;

        using SKPath.RawIterator iterator = path.CreateRawIterator();
        SKPathVerb verb;

        while ((verb = iterator.Next(points)) is not SKPathVerb.Done)
        {
            if (verb is SKPathVerb.Move)
            {
                if (hasOpenContour)
                {
                    bounds.Add(new(minX, minY, maxX, maxY));
                }

                hasOpenContour = true;
                minX = maxX = points[0].X;
                minY = maxY = points[0].Y;

                continue;
            }

            if (!hasOpenContour)
            {
                continue;
            }

            int pointCount = verb switch
            {
                SKPathVerb.Line => 1,
                SKPathVerb.Quad or SKPathVerb.Conic => 2,
                SKPathVerb.Cubic => 3,
                _ => 0
            };

            for (int i = 1; i <= pointCount; i++)
            {
                SKPoint point = points[i];
                minX = MathF.Min(minX, point.X);
                minY = MathF.Min(minY, point.Y);
                maxX = MathF.Max(maxX, point.X);
                maxY = MathF.Max(maxY, point.Y);
            }
        }

        if (hasOpenContour)
        {
            bounds.Add(new(minX, minY, maxX, maxY));
        }

        return bounds;
    }

    private static void CopySelectedContours(SKPath source, ReadOnlySpan<int> targets, ReadOnlySpan<SKPathBuilder> builders)
    {
        Span<SKPoint> points = stackalloc SKPoint[4];
        int contourIndex = -1;
        SKPathBuilder? active = null;

        using SKPath.RawIterator iterator = source.CreateRawIterator();
        SKPathVerb verb;

        while ((verb = iterator.Next(points)) is not SKPathVerb.Done)
        {
            if (verb is SKPathVerb.Move)
            {
                contourIndex++;
                int target = targets[contourIndex];
                active = target >= 0 ? builders[target] : null;
                active?.MoveTo(points[0]);

                continue;
            }

            if (active is null)
            {
                continue;
            }

            switch (verb)
            {
                case SKPathVerb.Line:
                    active.LineTo(points[1]);
                    break;

                case SKPathVerb.Quad:
                    active.QuadTo(points[1], points[2]);
                    break;

                case SKPathVerb.Conic:
                    active.ConicTo(points[1], points[2], iterator.ConicWeight());
                    break;

                case SKPathVerb.Cubic:
                    active.CubicTo(points[1], points[2], points[3]);
                    break;

                case SKPathVerb.Close:
                    active.Close();
                    break;
            }
        }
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

        if (auxPath?.IsEmpty is false)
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

    private class PathIndex(PathIndex.Segment[] segments, PathIndex.Chunk[] chunks)
    {
        private const int ChunkSize = 16;
        private const float FlatnessTolerance = 0.35f;

        public static readonly PathIndex Empty = new([], []);

        public bool IntersectsCircle(SKPoint point, float radius)
        {
            if (chunks.Length is 0)
            {
                return false;
            }

            float radiusSquared = radius * radius;

            for (int c = 0; c < chunks.Length; c++)
            {
                Chunk chunk = chunks[c];
                if (!SKRect.Inflate(chunk.Bounds, radius, radius).Contains(point.X, point.Y))
                {
                    continue;
                }

                int end = chunk.FirstSegment + chunk.SegmentCount;
                for (int i = chunk.FirstSegment; i < end; i++)
                {
                    if (PointToSegmentDistanceSquared(point, segments[i].Start, segments[i].End) <= radiusSquared)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IntersectsSweep(ReadOnlySpan<SKPoint> sweepPoints, SKRect sweepBounds, float radius)
        {
            if (chunks.Length is 0 || sweepPoints.IsEmpty)
            {
                return false;
            }

            if (sweepPoints.Length is 1)
            {
                return IntersectsCircle(sweepPoints[0], radius);
            }

            float radiusSquared = radius * radius;

            for (int c = 0; c < chunks.Length; c++)
            {
                Chunk chunk = chunks[c];
                if (!SKRect.Inflate(chunk.Bounds, radius, radius).IntersectsWith(sweepBounds))
                {
                    continue;
                }

                int end = chunk.FirstSegment + chunk.SegmentCount;

                for (int s = 0; s < sweepPoints.Length - 1; s++)
                {
                    SKPoint sweepStart = sweepPoints[s];
                    SKPoint sweepEnd = sweepPoints[s + 1];
                    SKRect stepBounds = new(MathF.Min(sweepStart.X, sweepEnd.X) - radius, MathF.Min(sweepStart.Y, sweepEnd.Y) - radius, MathF.Max(sweepStart.X, sweepEnd.X) + radius, MathF.Max(sweepStart.Y, sweepEnd.Y) + radius);

                    if (!chunk.Bounds.IntersectsWith(stepBounds))
                    {
                        continue;
                    }

                    for (int i = chunk.FirstSegment; i < end; i++)
                    {
                        if (SegmentToSegmentDistanceSquared(sweepStart, sweepEnd, segments[i].Start, segments[i].End) <= radiusSquared)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public bool IntersectsRect(SKRect rect)
        {
            if (chunks.Length is 0)
            {
                return false;
            }

            for (int c = 0; c < chunks.Length; c++)
            {
                Chunk chunk = chunks[c];
                if (!chunk.Bounds.IntersectsWith(rect))
                {
                    continue;
                }

                int end = chunk.FirstSegment + chunk.SegmentCount;
                for (int i = chunk.FirstSegment; i < end; i++)
                {
                    if (SegmentIntersectsRect(segments[i].Start, segments[i].End, rect))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static PathIndex Build(SKPath path)
        {
            if (path.IsEmpty)
            {
                return Empty;
            }

            if (path.PointCount is 1)
            {
                SKPoint point = path.GetPoint(0);

                return new([new(point, point)], [new(new(point.X, point.Y, point.X, point.Y), 0, 1)]);
            }

            List<Segment> collected = [];
            Span<SKPoint> points = stackalloc SKPoint[4];
            SKPoint subpathStart = SKPoint.Empty;
            SKPoint current = SKPoint.Empty;

            using SKPath.Iterator iterator = path.CreateIterator(forceClose: false);
            SKPathVerb verb;

            while ((verb = iterator.Next(points)) is not SKPathVerb.Done)
            {
                switch (verb)
                {
                    case SKPathVerb.Move:
                        subpathStart = current = points[0];
                        break;

                    case SKPathVerb.Line:
                        collected.Add(new(points[0], points[1]));
                        current = points[1];
                        break;

                    case SKPathVerb.Quad:
                        FlattenQuad(collected, points[0], points[1], points[2]);
                        current = points[2];
                        break;

                    case SKPathVerb.Conic:
                        FlattenConic(collected, points[0], points[1], points[2], iterator.ConicWeight());
                        current = points[2];
                        break;

                    case SKPathVerb.Cubic:
                        FlattenCubic(collected, points[0], points[1], points[2], points[3]);
                        current = points[3];
                        break;

                    case SKPathVerb.Close:
                        if (current != subpathStart)
                        {
                            collected.Add(new(current, subpathStart));
                            current = subpathStart;
                        }
                        break;
                }
            }

            if (collected.Count is 0)
            {
                return Empty;
            }

            Segment[] segmentArray = [.. collected];
            int chunkCount = (segmentArray.Length + ChunkSize - 1) / ChunkSize;
            Chunk[] chunkArray = new Chunk[chunkCount];

            for (int c = 0; c < chunkCount; c++)
            {
                int first = c * ChunkSize;
                int count = Math.Min(ChunkSize, segmentArray.Length - first);
                Segment initial = segmentArray[first];

                float minX = MathF.Min(initial.Start.X, initial.End.X);
                float minY = MathF.Min(initial.Start.Y, initial.End.Y);
                float maxX = MathF.Max(initial.Start.X, initial.End.X);
                float maxY = MathF.Max(initial.Start.Y, initial.End.Y);

                for (int i = first + 1; i < first + count; i++)
                {
                    Segment segment = segmentArray[i];
                    minX = MathF.Min(minX, MathF.Min(segment.Start.X, segment.End.X));
                    minY = MathF.Min(minY, MathF.Min(segment.Start.Y, segment.End.Y));
                    maxX = MathF.Max(maxX, MathF.Max(segment.Start.X, segment.End.X));
                    maxY = MathF.Max(maxY, MathF.Max(segment.Start.Y, segment.End.Y));
                }

                chunkArray[c] = new(new(minX, minY, maxX, maxY), first, count);
            }

            return new(segmentArray, chunkArray);
        }

        private static void FlattenQuad(List<Segment> segments, SKPoint p0, SKPoint p1, SKPoint p2)
        {
            float dx = p0.X - (2.0f * p1.X) + p2.X;
            float dy = p0.Y - (2.0f * p1.Y) + p2.Y;
            float deviation = MathF.Sqrt((dx * dx) + (dy * dy)) * 0.25f;
            int steps = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(deviation / FlatnessTolerance)), 1, 16);

            SKPoint previous = p0;

            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float u = 1.0f - t;
                SKPoint next = new((u * u * p0.X) + (2.0f * u * t * p1.X) + (t * t * p2.X), (u * u * p0.Y) + (2.0f * u * t * p1.Y) + (t * t * p2.Y));

                segments.Add(new(previous, next));
                previous = next;
            }
        }

        private static void FlattenConic(List<Segment> segments, SKPoint p0, SKPoint p1, SKPoint p2, float weight)
        {
            float factor = weight / (1.0f + weight);
            float dx = (p1.X - ((p0.X + p2.X) * 0.5f)) * factor;
            float dy = (p1.Y - ((p0.Y + p2.Y) * 0.5f)) * factor;
            float deviation = MathF.Sqrt((dx * dx) + (dy * dy));
            int steps = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(deviation / FlatnessTolerance)) * 2, 2, 16);

            SKPoint previous = p0;

            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float u = 1.0f - t;
                float w0 = u * u;
                float w1 = 2.0f * weight * u * t;
                float w2 = t * t;
                float invW = 1.0f / (w0 + w1 + w2);
                SKPoint next = new(((w0 * p0.X) + (w1 * p1.X) + (w2 * p2.X)) * invW, ((w0 * p0.Y) + (w1 * p1.Y) + (w2 * p2.Y)) * invW);

                segments.Add(new(previous, next));
                previous = next;
            }
        }

        private static void FlattenCubic(List<Segment> segments, SKPoint p0, SKPoint p1, SKPoint p2, SKPoint p3)
        {
            float d1x = MathF.Abs((3.0f * p1.X) - (2.0f * p0.X) - p3.X);
            float d1y = MathF.Abs((3.0f * p1.Y) - (2.0f * p0.Y) - p3.Y);
            float d2x = MathF.Abs((3.0f * p2.X) - p0.X - (2.0f * p3.X));
            float d2y = MathF.Abs((3.0f * p2.Y) - p0.Y - (2.0f * p3.Y));
            float deviation = MathF.Max(MathF.Max(d1x, d2x), MathF.Max(d1y, d2y)) * 0.125f;
            int steps = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(deviation / FlatnessTolerance)), 1, 16);

            SKPoint previous = p0;

            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float u = 1.0f - t;
                float u2 = u * u;
                float t2 = t * t;
                SKPoint next = new((u2 * u * p0.X) + (3.0f * u2 * t * p1.X) + (3.0f * u * t2 * p2.X) + (t2 * t * p3.X), (u2 * u * p0.Y) + (3.0f * u2 * t * p1.Y) + (3.0f * u * t2 * p2.Y) + (t2 * t * p3.Y));

                segments.Add(new(previous, next));
                previous = next;
            }
        }

        private static float PointToSegmentDistanceSquared(SKPoint point, SKPoint start, SKPoint end)
        {
            float abX = end.X - start.X;
            float abY = end.Y - start.Y;
            float lengthSquared = (abX * abX) + (abY * abY);
            if (lengthSquared <= 0.000001f)
            {
                float dx = point.X - start.X;
                float dy = point.Y - start.Y;

                return (dx * dx) + (dy * dy);
            }

            float t = Math.Clamp((((point.X - start.X) * abX) + ((point.Y - start.Y) * abY)) / lengthSquared, 0.0f, 1.0f);
            float projX = start.X + (t * abX) - point.X;
            float projY = start.Y + (t * abY) - point.Y;

            return (projX * projX) + (projY * projY);
        }

        private static float SegmentToSegmentDistanceSquared(SKPoint a0, SKPoint a1, SKPoint b0, SKPoint b1)
        {
            if (SegmentsIntersect(a0, a1, b0, b1))
            {
                return 0.0f;
            }

            float d0 = PointToSegmentDistanceSquared(a0, b0, b1);
            float d1 = PointToSegmentDistanceSquared(a1, b0, b1);
            float d2 = PointToSegmentDistanceSquared(b0, a0, a1);
            float d3 = PointToSegmentDistanceSquared(b1, a0, a1);

            return MathF.Min(MathF.Min(d0, d1), MathF.Min(d2, d3));
        }

        private static bool SegmentsIntersect(SKPoint a0, SKPoint a1, SKPoint b0, SKPoint b1)
        {
            float abX = a1.X - a0.X;
            float abY = a1.Y - a0.Y;
            float cdX = b1.X - b0.X;
            float cdY = b1.Y - b0.Y;
            float denominator = (abX * cdY) - (abY * cdX);

            if (MathF.Abs(denominator) <= 0.000001f)
            {
                return false;
            }

            float acX = b0.X - a0.X;
            float acY = b0.Y - a0.Y;
            float t = ((acX * cdY) - (acY * cdX)) / denominator;
            float u = ((acX * abY) - (acY * abX)) / denominator;

            return t >= 0.0f && t <= 1.0f && u >= 0.0f && u <= 1.0f;
        }

        private static bool SegmentIntersectsRect(SKPoint start, SKPoint end, SKRect rect)
        {
            float tMin = 0.0f;
            float tMax = 1.0f;

            return ClipSlab(start.X, end.X - start.X, rect.Left, rect.Right, ref tMin, ref tMax) && ClipSlab(start.Y, end.Y - start.Y, rect.Top, rect.Bottom, ref tMin, ref tMax);
        }

        private static bool ClipSlab(float origin, float delta, float min, float max, ref float tMin, ref float tMax)
        {
            if (MathF.Abs(delta) <= 0.000001f)
            {
                return origin >= min && origin <= max;
            }

            float inverseDelta = 1.0f / delta;
            float t1 = (min - origin) * inverseDelta;
            float t2 = (max - origin) * inverseDelta;
            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
            }

            tMin = MathF.Max(tMin, t1);
            tMax = MathF.Min(tMax, t2);

            return tMin <= tMax;
        }

        public readonly struct Segment(SKPoint start, SKPoint end)
        {
            public readonly SKPoint Start = start;

            public readonly SKPoint End = end;
        }

        public readonly struct Chunk(SKRect bounds, int firstSegment, int segmentCount)
        {
            public readonly SKRect Bounds = bounds;

            public readonly int FirstSegment = firstSegment;

            public readonly int SegmentCount = segmentCount;
        }
    }
}
