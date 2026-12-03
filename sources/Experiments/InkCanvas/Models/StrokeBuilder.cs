using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Models;

internal class StrokeBuilder : DisposableObject
{
    private const byte ShapeInteriorAlpha = 44;
    private const int CapSubdivisions = 6;
    private const float InputStabilization = 0.62f;

    private readonly List<StrokeSample> samples = [];
    private readonly List<SKPoint> tangents = [];
    private readonly List<SKPoint> leftEdge = [];
    private readonly List<SKPoint> rightEdge = [];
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
    private float activeZoom = 1.0f;
    private bool isShapeFilled;
    private bool isConstrained;
    private SKPoint startPoint;
    private SKPoint currentPoint;
    private SKPoint stabilizedPoint;
    private float smoothedSpeed;
    private SKPath? previewPath;
    private SKPath? previewInteriorPath;
    private bool isPreviewDirty;

    public bool IsActive { get; private set; }

    public ToolKind ActiveTool => activeTool;

    public void Begin(ToolKind tool,
                      SKPoint startWorld,
                      double timeSeconds,
                      SKColor color,
                      float width,
                      float zoom,
                      bool isShapeFilled)
    {
        ResetPreview();
        samples.Clear();

        activeTool = tool;
        activeColor = color;
        baseWidth = width;
        activeZoom = MathF.Max(0.1f, zoom);
        this.isShapeFilled = isShapeFilled;
        isConstrained = false;
        startPoint = startWorld;
        currentPoint = startWorld;
        stabilizedPoint = startWorld;
        smoothedSpeed = 0.0f;
        IsActive = true;

        float initialHalfWidth = tool is ToolKind.Pen ? width * 0.44f : width * 0.5f;
        samples.Add(new(startWorld, timeSeconds, initialHalfWidth));
        isPreviewDirty = true;
    }

    public void Update(SKPoint worldPoint, double timeSeconds, float zoom, bool constrain)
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

        StrokeSample previous = samples[^1];
        float dx = stabilizedPoint.X - previous.Position.X;
        float dy = stabilizedPoint.Y - previous.Position.Y;
        float distanceSquared = (dx * dx) + (dy * dy);
        float minDistance = MathF.Max(0.45f, 1.5f / activeZoom);

        if (distanceSquared < (minDistance * minDistance))
        {
            return;
        }

        float distance = MathF.Sqrt(distanceSquared);
        float deltaSeconds = (float)Math.Max(0.001, timeSeconds - previous.TimeSeconds);
        float speed = (distance * activeZoom) / deltaSeconds;

        smoothedSpeed = (smoothedSpeed * 0.68f) + (speed * 0.32f);

        float halfWidth = baseWidth * 0.5f;
        if (activeTool is ToolKind.Pen)
        {
            float normalizedSpeed = Math.Clamp((smoothedSpeed - 110.0f) / 1450.0f, 0.0f, 1.0f);
            float targetFactor = 1.15f - (normalizedSpeed * 0.68f);
            float ramp = Math.Clamp((samples.Count + 1) / 3.5f, 0.60f, 1.0f);
            float targetHalfWidth = baseWidth * 0.5f * targetFactor * ramp;

            halfWidth = (previous.HalfWidth * 0.58f) + (targetHalfWidth * 0.42f);
        }

        samples.Add(new(stabilizedPoint, timeSeconds, halfWidth));
        currentPoint = stabilizedPoint;
        isPreviewDirty = true;
    }

    public void DrawPreview(SKCanvas canvas, SKPaint fillPaint)
    {
        if (!IsActive)
        {
            return;
        }

        if (isPreviewDirty)
        {
            RebuildPreview();
        }

        if (previewInteriorPath is not null && !previewInteriorPath.IsEmpty)
        {
            fillPaint.Color = activeColor.WithAlpha(ShapeInteriorAlpha);
            canvas.DrawPath(previewInteriorPath, fillPaint);
        }

        if (previewPath is not null && !previewPath.IsEmpty)
        {
            fillPaint.Color = activeColor;
            canvas.DrawPath(previewPath, fillPaint);
        }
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
                samples.Clear();

                return null;
            }
        }

        (SKPath outline, SKPath? interior) = BuildFinalGeometry();

        samples.Clear();

        if (outline.IsEmpty && (interior is null || interior.IsEmpty))
        {
            interior?.Dispose();
            outline.Dispose();

            return null;
        }

        return new(outline, activeColor, interior, interior is null ? (byte)0 : ShapeInteriorAlpha);
    }

    public void Cancel()
    {
        IsActive = false;
        samples.Clear();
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

        (SKPath outline, SKPath? interior) = BuildGeometry();
        previewPath = outline;
        previewInteriorPath = interior;
        isPreviewDirty = false;
    }

    private (SKPath Outline, SKPath? Interior) BuildFinalGeometry()
    {
        (SKPath outline, SKPath? interior) = BuildGeometry();

        if (activeTool is ToolKind.Pen && !outline.IsEmpty)
        {
            SKPath? simplified = outline.Simplify();
            if (simplified is not null && !simplified.IsEmpty)
            {
                outline.Dispose();
                outline = simplified;
            }
            else
            {
                simplified?.Dispose();
            }
        }

        return (outline, interior);
    }

    private (SKPath Outline, SKPath? Interior) BuildGeometry()
    {
        return activeTool switch
        {
            ToolKind.Pen => (BuildVariableWidthRibbon(), null),

            ToolKind.Marker or
            ToolKind.Highlighter => (BuildUniformFreehand(), null),

            ToolKind.Line => (BuildLine(), null),

            ToolKind.Arrow => (BuildArrow(), null),

            ToolKind.Rectangle => BuildRectangle(),

            ToolKind.Ellipse => BuildEllipse(),

            _ => (new(), null)
        };
    }

    private SKPath BuildUniformFreehand()
    {
        if (samples.Count is 0)
        {
            return new();
        }

        pathBuilder.Reset();

        if (samples.Count is 1)
        {
            SKPoint center = samples[0].Position;
            pathBuilder.AddCircle(center.X, center.Y, baseWidth * 0.5f);

            return pathBuilder.Detach();
        }

        pathBuilder.MoveTo(samples[0].Position);

        if (samples.Count is 2)
        {
            pathBuilder.LineTo(samples[1].Position);
        }
        else
        {
            for (int i = 1; i < samples.Count - 1; i++)
            {
                SKPoint current = samples[i].Position;
                SKPoint next = samples[i + 1].Position;
                SKPoint mid = new((current.X + next.X) * 0.5f, (current.Y + next.Y) * 0.5f);

                pathBuilder.QuadTo(current, mid);
            }

            pathBuilder.LineTo(samples[^1].Position);
        }

        using SKPath centerline = pathBuilder.Detach();

        geometryPaint.StrokeWidth = baseWidth;
        geometryPaint.StrokeCap = SKStrokeCap.Round;
        geometryPaint.StrokeJoin = SKStrokeJoin.Round;

        return geometryPaint.GetFillPath(centerline) ?? new();
    }

    private SKPath BuildVariableWidthRibbon()
    {
        int count = samples.Count;

        if (count is 0)
        {
            return new();
        }

        pathBuilder.Reset();

        if (count is 1)
        {
            SKPoint center = samples[0].Position;
            pathBuilder.AddCircle(center.X, center.Y, baseWidth * 0.5f);

            return pathBuilder.Detach();
        }

        tangents.Clear();
        leftEdge.Clear();
        rightEdge.Clear();

        SKPoint lastDirection = new(1.0f, 0.0f);

        for (int i = 0; i < count; i++)
        {
            SKPoint prev = i > 0 ? samples[i - 1].Position : samples[i].Position;
            SKPoint next = i < count - 1 ? samples[i + 1].Position : samples[i].Position;
            float dx = next.X - prev.X;
            float dy = next.Y - prev.Y;
            float length = MathF.Sqrt((dx * dx) + (dy * dy));

            if (length > 0.0001f)
            {
                lastDirection = new(dx / length, dy / length);
            }

            tangents.Add(lastDirection);
        }

        for (int i = 0; i < count; i++)
        {
            SKPoint direction = tangents[i];

            if (i > 0 && i < count - 1)
            {
                float sx = (tangents[i - 1].X * 0.25f) + (direction.X * 0.50f) + (tangents[i + 1].X * 0.25f);
                float sy = (tangents[i - 1].Y * 0.25f) + (direction.Y * 0.50f) + (tangents[i + 1].Y * 0.25f);
                float slen = MathF.Sqrt((sx * sx) + (sy * sy));

                if (slen > 0.0001f)
                {
                    direction = new(sx / slen, sy / slen);
                }
            }

            SKPoint normal = new(-direction.Y, direction.X);
            float radius = samples[i].HalfWidth;
            SKPoint point = samples[i].Position;

            leftEdge.Add(new(point.X + (normal.X * radius), point.Y + (normal.Y * radius)));
            rightEdge.Add(new(point.X - (normal.X * radius), point.Y - (normal.Y * radius)));
        }

        pathBuilder.MoveTo(leftEdge[0]);

        for (int i = 1; i < count - 1; i++)
        {
            SKPoint current = leftEdge[i];
            SKPoint next = leftEdge[i + 1];
            pathBuilder.QuadTo(current, new((current.X + next.X) * 0.5f, (current.Y + next.Y) * 0.5f));
        }

        pathBuilder.LineTo(leftEdge[^1]);

        SKPoint endCenter = samples[^1].Position;
        SKPoint endLeft = leftEdge[^1];
        float endRadius = MathF.Sqrt(((endLeft.X - endCenter.X) * (endLeft.X - endCenter.X)) + ((endLeft.Y - endCenter.Y) * (endLeft.Y - endCenter.Y)));
        float endStartAngle = MathF.Atan2(endLeft.Y - endCenter.Y, endLeft.X - endCenter.X);

        for (int step = 1; step < CapSubdivisions; step++)
        {
            float angle = endStartAngle - ((MathF.PI * step) / CapSubdivisions);
            pathBuilder.LineTo(endCenter.X + (MathF.Cos(angle) * endRadius), endCenter.Y + (MathF.Sin(angle) * endRadius));
        }

        pathBuilder.LineTo(rightEdge[^1]);

        for (int i = count - 2; i >= 1; i--)
        {
            SKPoint current = rightEdge[i];
            SKPoint next = rightEdge[i - 1];
            pathBuilder.QuadTo(current, new((current.X + next.X) * 0.5f, (current.Y + next.Y) * 0.5f));
        }

        pathBuilder.LineTo(rightEdge[0]);

        SKPoint startCenter = samples[0].Position;
        SKPoint startRight = rightEdge[0];
        float startRadius = MathF.Sqrt(((startRight.X - startCenter.X) * (startRight.X - startCenter.X)) + ((startRight.Y - startCenter.Y) * (startRight.Y - startCenter.Y)));
        float startCapAngle = MathF.Atan2(startRight.Y - startCenter.Y, startRight.X - startCenter.X);

        for (int step = 1; step < CapSubdivisions; step++)
        {
            float angle = startCapAngle - ((MathF.PI * step) / CapSubdivisions);
            pathBuilder.LineTo(startCenter.X + (MathF.Cos(angle) * startRadius), startCenter.Y + (MathF.Sin(angle) * startRadius));
        }

        pathBuilder.Close();

        return pathBuilder.Detach();
    }

    private SKPath BuildLine()
    {
        SKPoint end = isConstrained ? SnapLineEndpoint(startPoint, currentPoint) : currentPoint;

        pathBuilder.Reset();
        pathBuilder.MoveTo(startPoint);
        pathBuilder.LineTo(end);

        using SKPath centerline = pathBuilder.Detach();

        geometryPaint.StrokeWidth = baseWidth;
        geometryPaint.StrokeCap = SKStrokeCap.Round;
        geometryPaint.StrokeJoin = SKStrokeJoin.Round;

        return geometryPaint.GetFillPath(centerline) ?? new();
    }

    private SKPath BuildArrow()
    {
        SKPoint end = isConstrained ? SnapLineEndpoint(startPoint, currentPoint) : currentPoint;
        float dx = end.X - startPoint.X;
        float dy = end.Y - startPoint.Y;
        float length = MathF.Sqrt((dx * dx) + (dy * dy));

        if (length < 1.0f)
        {
            return new();
        }

        float ux = dx / length;
        float uy = dy / length;
        float nx = -uy;
        float ny = ux;

        float headLength = MathF.Min(length * 0.52f, MathF.Max(baseWidth * 3.8f, 14.0f));
        float headHalfWidth = MathF.Max(baseWidth * 2.0f, 7.5f);
        SKPoint shaftEnd = new(end.X - (ux * headLength * 0.72f), end.Y - (uy * headLength * 0.72f));

        pathBuilder.Reset();
        pathBuilder.MoveTo(startPoint);
        pathBuilder.LineTo(shaftEnd);

        using SKPath shaftCenter = pathBuilder.Detach();

        geometryPaint.StrokeWidth = baseWidth;
        geometryPaint.StrokeCap = SKStrokeCap.Round;
        geometryPaint.StrokeJoin = SKStrokeJoin.Round;

        using SKPath shaftOutline = geometryPaint.GetFillPath(shaftCenter) ?? new();

        SKPoint baseCenter = new(end.X - (ux * headLength), end.Y - (uy * headLength));
        SKPoint leftWing = new(baseCenter.X + (nx * headHalfWidth), baseCenter.Y + (ny * headHalfWidth));
        SKPoint rightWing = new(baseCenter.X - (nx * headHalfWidth), baseCenter.Y - (ny * headHalfWidth));

        pathBuilder.Reset();
        pathBuilder.MoveTo(end);
        pathBuilder.LineTo(leftWing);
        pathBuilder.LineTo(shaftEnd);
        pathBuilder.LineTo(rightWing);
        pathBuilder.Close();

        using SKPath arrowHead = pathBuilder.Detach();

        return shaftOutline.Op(arrowHead, SKPathOp.Union) ?? new(arrowHead);
    }

    private (SKPath Outline, SKPath? Interior) BuildRectangle()
    {
        SKRect rect = BuildShapeRect(startPoint, currentPoint, isConstrained);

        if (rect.Width < 1.0f && rect.Height < 1.0f)
        {
            return (new(), null);
        }

        float cornerRadius = MathF.Min(6.0f, MathF.Min(rect.Width, rect.Height) * 0.2f);

        pathBuilder.Reset();
        pathBuilder.AddRoundRect(rect, cornerRadius, cornerRadius, SKPathDirection.Clockwise);

        using SKPath shapePath = pathBuilder.Detach();

        geometryPaint.StrokeWidth = baseWidth;
        geometryPaint.StrokeCap = SKStrokeCap.Round;
        geometryPaint.StrokeJoin = SKStrokeJoin.Round;

        SKPath outline = geometryPaint.GetFillPath(shapePath) ?? new();
        SKPath? interior = isShapeFilled ? new(shapePath) : null;

        return (outline, interior);
    }

    private (SKPath Outline, SKPath? Interior) BuildEllipse()
    {
        SKRect rect = BuildShapeRect(startPoint, currentPoint, isConstrained);

        if (rect.Width < 1.0f && rect.Height < 1.0f)
        {
            return (new(), null);
        }

        pathBuilder.Reset();
        pathBuilder.AddOval(rect, SKPathDirection.Clockwise);

        using SKPath shapePath = pathBuilder.Detach();

        geometryPaint.StrokeWidth = baseWidth;
        geometryPaint.StrokeCap = SKStrokeCap.Round;
        geometryPaint.StrokeJoin = SKStrokeJoin.Round;

        SKPath outline = geometryPaint.GetFillPath(shapePath) ?? new();
        SKPath? interior = isShapeFilled ? new(shapePath) : null;

        return (outline, interior);
    }

    private void ResetPreview()
    {
        previewPath?.Dispose();
        previewPath = null;
        previewInteriorPath?.Dispose();
        previewInteriorPath = null;
        isPreviewDirty = false;
    }

    public static bool IsShapeTool(ToolKind tool)
    {
        return tool is ToolKind.Line or ToolKind.Arrow or ToolKind.Rectangle or ToolKind.Ellipse;
    }

    public static bool IsDrawingTool(ToolKind tool)
    {
        return tool is ToolKind.Pen or ToolKind.Marker or ToolKind.Highlighter or ToolKind.Line or ToolKind.Arrow or ToolKind.Rectangle or ToolKind.Ellipse;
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

    private readonly struct StrokeSample(SKPoint position, double timeSeconds, float halfWidth)
    {
        public readonly SKPoint Position = position;

        public readonly double TimeSeconds = timeSeconds;

        public readonly float HalfWidth = halfWidth;
    }
}
