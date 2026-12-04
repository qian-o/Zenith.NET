using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Helpers;

internal static class RenderHelper
{
    public static void DrawStroke(SKCanvas canvas, InkStroke stroke, SKPaint fillPaint, SKPaint strokePaint)
    {
        using SKPathBuilder? localBuilder = stroke.IsArrow ? new() : null;

        DrawGeometry(canvas, stroke.Path, stroke.AuxPath, stroke.Color, stroke.StrokeWidth, stroke.IsFilled, stroke.IsArrow, fillPaint, strokePaint, localBuilder);
    }

    public static void DrawGeometry(SKCanvas canvas,
                                    SKPath? path,
                                    SKPath? auxPath,
                                    SKColor color,
                                    float strokeWidth,
                                    bool isFilled,
                                    bool isArrow,
                                    SKPaint fillPaint,
                                    SKPaint strokePaint,
                                    SKPathBuilder? builder)
    {
        if (strokeWidth > 0.0f)
        {
            if (isArrow && path is not null && path.PointCount >= 2 && builder is not null)
            {
                DrawArrow(canvas, path.GetPoint(0), path.GetPoint(1), color, strokeWidth, fillPaint, strokePaint, builder);

                return;
            }

            if (isFilled && path?.IsEmpty == false)
            {
                fillPaint.Color = color.WithAlpha(StrokeBuilder.ShapeInteriorAlpha);
                canvas.DrawPath(path, fillPaint);
            }

            if (path is not null && path.PointCount is 1)
            {
                fillPaint.Color = color;
                canvas.DrawCircle(path.GetPoint(0), strokeWidth * 0.5f, fillPaint);
            }
            else if (path?.IsEmpty == false)
            {
                strokePaint.Color = color;
                strokePaint.StrokeWidth = strokeWidth;
                strokePaint.StrokeCap = SKStrokeCap.Round;
                strokePaint.StrokeJoin = SKStrokeJoin.Round;
                canvas.DrawPath(path, strokePaint);
            }

            return;
        }

        if (auxPath?.IsEmpty == false)
        {
            fillPaint.Color = color.WithAlpha(StrokeBuilder.ShapeInteriorAlpha);
            canvas.DrawPath(auxPath, fillPaint);
        }

        if (path?.IsEmpty == false)
        {
            fillPaint.Color = color;
            canvas.DrawPath(path, fillPaint);
        }
    }

    public static void DrawArrow(SKCanvas canvas,
                                 SKPoint start,
                                 SKPoint end,
                                 SKColor color,
                                 float strokeWidth,
                                 SKPaint fillPaint,
                                 SKPaint strokePaint,
                                 SKPathBuilder builder)
    {
        if (!InkStroke.TryComputeArrowGeometry(start, end, strokeWidth, out SKPoint shaftEnd, out SKPoint leftWing, out SKPoint rightWing))
        {
            return;
        }

        strokePaint.Color = color;
        strokePaint.StrokeWidth = strokeWidth;
        strokePaint.StrokeCap = SKStrokeCap.Round;
        strokePaint.StrokeJoin = SKStrokeJoin.Round;
        canvas.DrawLine(start, shaftEnd, strokePaint);

        builder.Reset();
        builder.MoveTo(end);
        builder.LineTo(leftWing);
        builder.LineTo(rightWing);
        builder.Close();

        using SKPath head = builder.Detach();

        fillPaint.Color = color;
        canvas.DrawPath(head, fillPaint);
    }

    public static void DrawStrokeHighlight(SKCanvas canvas, InkStroke stroke, SKColor highlightColor, float strokeWidth, SKPaint strokePaint, SKPathBuilder builder)
    {
        strokePaint.Color = highlightColor;
        strokePaint.StrokeCap = SKStrokeCap.Round;
        strokePaint.StrokeJoin = SKStrokeJoin.Round;

        if (stroke.StrokeWidth > 0.0f)
        {
            if (stroke.IsArrow)
            {
                SKPoint start = stroke.Path.GetPoint(0);
                SKPoint end = stroke.Path.GetPoint(1);

                if (InkStroke.TryComputeArrowGeometry(start, end, stroke.StrokeWidth, out SKPoint shaftEnd, out SKPoint leftWing, out SKPoint rightWing))
                {
                    strokePaint.StrokeWidth = stroke.StrokeWidth + (strokeWidth * 1.6f);
                    canvas.DrawLine(start, shaftEnd, strokePaint);

                    builder.Reset();
                    builder.MoveTo(end);
                    builder.LineTo(leftWing);
                    builder.LineTo(rightWing);
                    builder.Close();

                    using SKPath head = builder.Detach();

                    strokePaint.StrokeWidth = strokeWidth;
                    canvas.DrawPath(head, strokePaint);
                }

                return;
            }

            strokePaint.StrokeWidth = stroke.StrokeWidth + (strokeWidth * 1.6f);

            if (stroke.Path.PointCount is 1)
            {
                canvas.DrawCircle(stroke.Path.GetPoint(0), (stroke.StrokeWidth * 0.5f) + strokeWidth, strokePaint);
            }
            else if (!stroke.Path.IsEmpty)
            {
                canvas.DrawPath(stroke.Path, strokePaint);
            }

            return;
        }

        strokePaint.StrokeWidth = strokeWidth;

        if (!stroke.Path.IsEmpty)
        {
            canvas.DrawPath(stroke.Path, strokePaint);
        }
        else if (stroke.AuxPath?.IsEmpty == false)
        {
            canvas.DrawPath(stroke.AuxPath, strokePaint);
        }
    }
}
