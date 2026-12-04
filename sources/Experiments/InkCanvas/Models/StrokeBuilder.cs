using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class StrokeBuilder : DisposableObject
{
    public const byte ShapeInteriorAlpha = 44;

    private const float InputStabilization = 0.62f;

    private readonly List<SKPoint> points = [];
    private readonly SKPathBuilder pathBuilder = new();
    private readonly SKPaint geometryPaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round
    };

    private ToolKind activeTool;
    private SKColor activeColor;
    private float baseWidth;
    private int activeSizeIndex;
    private float activeZoom = 1.0f;
    private bool isShapeFilled;
    private bool isConstrained;
    private SKPoint startPoint;
    private SKPoint currentPoint;
    private SKPoint stabilizedPoint;
    private SKPath? previewPath;
    private bool isPreviewDirty;

    public bool IsActive { get; private set; }

    public SKColor ActiveColor => activeColor;

    public void Begin(ToolKind tool,
                      SKPoint startWorld,
                      SKColor color,
                      float width,
                      int sizeIndex,
                      float zoom,
                      bool isShapeFilled)
    {
        ResetPreview();
        points.Clear();

        activeTool = tool;
        activeColor = color;
        baseWidth = width;
        activeSizeIndex = sizeIndex;
        activeZoom = MathF.Max(0.1f, zoom);
        this.isShapeFilled = isShapeFilled;
        isConstrained = false;
        startPoint = startWorld;
        currentPoint = startWorld;
        stabilizedPoint = startWorld;
        IsActive = true;

        points.Add(startWorld);
        isPreviewDirty = true;
    }

    public void Update(SKPoint worldPoint, float zoom, bool constrain)
    {
        if (!IsActive)
        {
            return;
        }

        activeZoom = MathF.Max(0.1f, zoom);

        if (IsShapeTool(activeTool))
        {
            if (worldPoint == currentPoint && constrain == isConstrained)
            {
                return;
            }

            currentPoint = worldPoint;
            isConstrained = constrain;
            isPreviewDirty = true;

            return;
        }

        stabilizedPoint = new(stabilizedPoint.X + ((worldPoint.X - stabilizedPoint.X) * InputStabilization), stabilizedPoint.Y + ((worldPoint.Y - stabilizedPoint.Y) * InputStabilization));

        SKPoint previous = points[^1];
        float dx = stabilizedPoint.X - previous.X;
        float dy = stabilizedPoint.Y - previous.Y;
        float distanceSquared = (dx * dx) + (dy * dy);
        float minDistance = MathF.Max(0.45f, 1.5f / activeZoom);
        if (distanceSquared < (minDistance * minDistance))
        {
            return;
        }

        points.Add(stabilizedPoint);
        currentPoint = stabilizedPoint;
        isPreviewDirty = true;
    }

    public (SKPath? Path, float StrokeWidth, bool IsFilled, bool IsHighlighter, bool IsArrow) GetPreviewData()
    {
        if (!IsActive)
        {
            return (null, 0.0f, false, false, false);
        }

        if (isPreviewDirty)
        {
            RebuildPreview();
        }

        bool isHighlighter = activeTool is ToolKind.Highlighter;
        bool canFill = activeTool is ToolKind.Rectangle or ToolKind.Ellipse;
        bool isArrow = activeTool is ToolKind.Arrow;

        return (previewPath, isHighlighter ? 0.0f : baseWidth, canFill && isShapeFilled, isHighlighter, isArrow);
    }

    public InkStroke? Complete()
    {
        if (!IsActive)
        {
            return null;
        }

        IsActive = false;
        ResetPreview();

        if (IsShapeTool(activeTool))
        {
            float dx = currentPoint.X - startPoint.X;
            float dy = currentPoint.Y - startPoint.Y;
            float minDrag = 3.0f / activeZoom;
            if (((dx * dx) + (dy * dy)) < (minDrag * minDrag))
            {
                points.Clear();

                return null;
            }
        }

        SKPath path = BuildGeometry();

        points.Clear();

        if (path.IsEmpty)
        {
            path.Dispose();

            return null;
        }

        bool isHighlighter = activeTool is ToolKind.Highlighter;
        bool canFill = activeTool is ToolKind.Rectangle or ToolKind.Ellipse;
        bool isArrow = activeTool is ToolKind.Arrow;

        return new(path, activeColor, isHighlighter ? 0.0f : baseWidth, activeSizeIndex, canFill, canFill && isShapeFilled, isHighlighter, isArrow);
    }

    public void Cancel()
    {
        IsActive = false;
        points.Clear();
        ResetPreview();
    }

    protected override void Destroy()
    {
        ResetPreview();
        geometryPaint?.Dispose();
        pathBuilder?.Dispose();
    }

    private void RebuildPreview()
    {
        ResetPreview();

        previewPath = BuildGeometry();
        isPreviewDirty = false;
    }

    private SKPath BuildGeometry()
    {
        return activeTool switch
        {
            ToolKind.Pen => BuildFreehandCenterline(),

            ToolKind.Highlighter => BuildHighlighterOutline(),

            ToolKind.Line or
            ToolKind.Arrow => BuildSegment(),

            ToolKind.Rectangle => BuildRectangle(),

            ToolKind.Ellipse => BuildEllipse(),

            _ => new()
        };
    }

    private SKPath BuildFreehandCenterline()
    {
        if (points.Count is 0)
        {
            return new();
        }

        pathBuilder.Reset();
        pathBuilder.MoveTo(points[0]);

        if (points.Count is 2)
        {
            pathBuilder.LineTo(points[1]);
        }
        else if (points.Count > 2)
        {
            for (int i = 1; i < points.Count - 1; i++)
            {
                SKPoint current = points[i];
                SKPoint next = points[i + 1];
                SKPoint mid = new((current.X + next.X) * 0.5f, (current.Y + next.Y) * 0.5f);

                pathBuilder.QuadTo(current, mid);
            }

            pathBuilder.LineTo(points[^1]);
        }

        return pathBuilder.Detach();
    }

    private SKPath BuildHighlighterOutline()
    {
        if (points.Count is 0)
        {
            return new();
        }

        if (points.Count is 1)
        {
            pathBuilder.Reset();
            pathBuilder.AddCircle(points[0].X, points[0].Y, baseWidth * 0.5f);

            return pathBuilder.Detach();
        }

        using SKPath centerline = BuildFreehandCenterline();

        geometryPaint.StrokeWidth = baseWidth;
        geometryPaint.StrokeCap = SKStrokeCap.Round;
        geometryPaint.StrokeJoin = SKStrokeJoin.Round;

        return InkStroke.SimplifyPath(geometryPaint.GetFillPath(centerline) ?? new());
    }

    private SKPath BuildSegment()
    {
        SKPoint end = isConstrained ? SnapLineEndpoint(startPoint, currentPoint) : currentPoint;
        float dx = end.X - startPoint.X;
        float dy = end.Y - startPoint.Y;
        if (activeTool is ToolKind.Arrow && ((dx * dx) + (dy * dy)) < 1.0f)
        {
            return new();
        }

        pathBuilder.Reset();
        pathBuilder.MoveTo(startPoint);
        pathBuilder.LineTo(end);

        return pathBuilder.Detach();
    }

    private SKPath BuildRectangle()
    {
        SKRect rect = BuildShapeRect(startPoint, currentPoint, isConstrained);
        if (rect.Width < 1.0f && rect.Height < 1.0f)
        {
            return new();
        }

        float cornerRadius = MathF.Min(6.0f, MathF.Min(rect.Width, rect.Height) * 0.2f);

        pathBuilder.Reset();
        pathBuilder.AddRoundRect(rect, cornerRadius, cornerRadius, SKPathDirection.Clockwise);

        return pathBuilder.Detach();
    }

    private SKPath BuildEllipse()
    {
        SKRect rect = BuildShapeRect(startPoint, currentPoint, isConstrained);
        if (rect.Width < 1.0f && rect.Height < 1.0f)
        {
            return new();
        }

        pathBuilder.Reset();
        pathBuilder.AddOval(rect, SKPathDirection.Clockwise);

        return pathBuilder.Detach();
    }

    private void ResetPreview()
    {
        previewPath?.Dispose();
        previewPath = null;
        isPreviewDirty = false;
    }

    public static bool IsShapeTool(ToolKind tool)
    {
        return tool is ToolKind.Line or ToolKind.Arrow or ToolKind.Rectangle or ToolKind.Ellipse;
    }

    public static bool IsDrawingTool(ToolKind tool)
    {
        return tool is ToolKind.Pen or ToolKind.Highlighter or ToolKind.Line or ToolKind.Arrow or ToolKind.Rectangle or ToolKind.Ellipse;
    }

    private static SKPoint SnapLineEndpoint(SKPoint origin, SKPoint target)
    {
        float dx = target.X - origin.X;
        float dy = target.Y - origin.Y;
        float length = MathF.Sqrt((dx * dx) + (dy * dy));
        if (length < 0.001f)
        {
            return target;
        }

        float angle = MathF.Atan2(dy, dx);
        float snappedAngle = MathF.Round(angle / (MathF.PI * 0.25f)) * (MathF.PI * 0.25f);

        return new(origin.X + (MathF.Cos(snappedAngle) * length), origin.Y + (MathF.Sin(snappedAngle) * length));
    }

    private static SKRect BuildShapeRect(SKPoint first, SKPoint second, bool square)
    {
        float dx = second.X - first.X;
        float dy = second.Y - first.Y;

        if (square)
        {
            float size = MathF.Max(MathF.Abs(dx), MathF.Abs(dy));
            dx = dx < 0.0f ? -size : size;
            dy = dy < 0.0f ? -size : size;
        }

        float x2 = first.X + dx;
        float y2 = first.Y + dy;

        return new(MathF.Min(first.X, x2), MathF.Min(first.Y, y2), MathF.Max(first.X, x2), MathF.Max(first.Y, y2));
    }
}
