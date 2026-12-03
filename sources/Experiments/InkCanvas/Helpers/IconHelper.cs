using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Helpers;

internal static class IconHelper
{
    public static void DrawToolIcon(SKCanvas canvas,
                                    ToolKind tool,
                                    SKRect bounds,
                                    SKColor color,
                                    SKPaint strokePaint,
                                    SKPaint fillPaint,
                                    SKPathBuilder builder)
    {
        float cx = bounds.MidX;
        float cy = bounds.MidY;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.44f;

        strokePaint.Color = color;
        strokePaint.StrokeWidth = 1.75f;
        strokePaint.StrokeCap = SKStrokeCap.Round;
        strokePaint.StrokeJoin = SKStrokeJoin.Round;

        fillPaint.Color = color;

        switch (tool)
        {
            case ToolKind.Select:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.54f), cy - (r * 0.78f));
                    builder.LineTo(cx - (r * 0.54f), cy + (r * 0.66f));
                    builder.LineTo(cx - (r * 0.14f), cy + (r * 0.28f));
                    builder.LineTo(cx + (r * 0.18f), cy + (r * 0.80f));
                    builder.LineTo(cx + (r * 0.42f), cy + (r * 0.68f));
                    builder.LineTo(cx + (r * 0.10f), cy + (r * 0.16f));
                    builder.LineTo(cx + (r * 0.62f), cy + (r * 0.16f));
                    builder.Close();

                    using SKPath cursorPath = builder.Detach();
                    canvas.DrawPath(cursorPath, strokePaint);
                }
                break;

            case ToolKind.Hand:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.56f), cy + (r * 0.08f));
                    builder.LineTo(cx - (r * 0.56f), cy - (r * 0.10f));
                    builder.QuadTo(cx - (r * 0.56f), cy - (r * 0.28f), cx - (r * 0.40f), cy - (r * 0.28f));
                    builder.LineTo(cx - (r * 0.34f), cy - (r * 0.14f));
                    builder.LineTo(cx - (r * 0.34f), cy - (r * 0.60f));
                    builder.QuadTo(cx - (r * 0.34f), cy - (r * 0.78f), cx - (r * 0.16f), cy - (r * 0.78f));
                    builder.QuadTo(cx - (r * 0.04f), cy - (r * 0.78f), cx - (r * 0.04f), cy - (r * 0.60f));
                    builder.LineTo(cx - (r * 0.04f), cy - (r * 0.68f));
                    builder.QuadTo(cx - (r * 0.04f), cy - (r * 0.84f), cx + (r * 0.12f), cy - (r * 0.84f));
                    builder.QuadTo(cx + (r * 0.26f), cy - (r * 0.84f), cx + (r * 0.26f), cy - (r * 0.66f));
                    builder.LineTo(cx + (r * 0.26f), cy - (r * 0.54f));
                    builder.QuadTo(cx + (r * 0.26f), cy - (r * 0.70f), cx + (r * 0.42f), cy - (r * 0.70f));
                    builder.QuadTo(cx + (r * 0.56f), cy - (r * 0.70f), cx + (r * 0.56f), cy - (r * 0.52f));
                    builder.LineTo(cx + (r * 0.56f), cy + (r * 0.24f));
                    builder.QuadTo(cx + (r * 0.56f), cy + (r * 0.78f), cx, cy + (r * 0.78f));
                    builder.QuadTo(cx - (r * 0.56f), cy + (r * 0.78f), cx - (r * 0.56f), cy + (r * 0.08f));
                    builder.Close();

                    using SKPath handPath = builder.Detach();
                    canvas.DrawPath(handPath, strokePaint);
                }
                break;

            case ToolKind.Pen:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.72f), cy + (r * 0.72f));
                    builder.LineTo(cx - (r * 0.44f), cy - (r * 0.08f));
                    builder.LineTo(cx + (r * 0.18f), cy - (r * 0.56f));
                    builder.LineTo(cx + (r * 0.56f), cy - (r * 0.18f));
                    builder.LineTo(cx + (r * 0.08f), cy + (r * 0.44f));
                    builder.Close();

                    using SKPath nibPath = builder.Detach();
                    canvas.DrawPath(nibPath, strokePaint);

                    canvas.DrawLine(cx + (r * 0.18f), cy - (r * 0.56f), cx + (r * 0.42f), cy - (r * 0.80f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.56f), cy - (r * 0.18f), cx + (r * 0.80f), cy - (r * 0.42f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.42f), cy - (r * 0.80f), cx + (r * 0.80f), cy - (r * 0.42f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.72f), cy + (r * 0.72f), cx - (r * 0.12f), cy + (r * 0.12f), strokePaint);
                    canvas.DrawCircle(cx - (r * 0.04f), cy + (r * 0.04f), 1.65f, fillPaint);
                }
                break;

            case ToolKind.Marker:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.72f), cy + (r * 0.72f));
                    builder.LineTo(cx - (r * 0.52f), cy + (r * 0.14f));
                    builder.LineTo(cx + (r * 0.34f), cy - (r * 0.72f));
                    builder.LineTo(cx + (r * 0.72f), cy - (r * 0.34f));
                    builder.LineTo(cx - (r * 0.14f), cy + (r * 0.52f));
                    builder.Close();

                    using SKPath markerPath = builder.Detach();
                    canvas.DrawPath(markerPath, strokePaint);
                    canvas.DrawLine(cx + (r * 0.08f), cy - (r * 0.46f), cx + (r * 0.46f), cy - (r * 0.08f), strokePaint);
                }
                break;

            case ToolKind.Highlighter:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.56f), cy + (r * 0.34f));
                    builder.LineTo(cx + (r * 0.16f), cy - (r * 0.70f));
                    builder.LineTo(cx + (r * 0.70f), cy - (r * 0.28f));
                    builder.LineTo(cx - (r * 0.02f), cy + (r * 0.64f));
                    builder.Close();

                    using SKPath bodyPath = builder.Detach();
                    canvas.DrawPath(bodyPath, strokePaint);

                    fillPaint.Color = color.WithAlpha((byte)(color.Alpha * 0.35f));
                    canvas.DrawRoundRect(new SKRect(cx - (r * 0.78f), cy + (r * 0.60f), cx + (r * 0.68f), cy + (r * 0.88f)), 1.5f, 1.5f, fillPaint);

                    strokePaint.StrokeWidth = 1.5f;
                    canvas.DrawLine(cx - (r * 0.74f), cy + (r * 0.74f), cx + (r * 0.64f), cy + (r * 0.74f), strokePaint);
                }
                break;

            case ToolKind.Line:
                {
                    canvas.DrawLine(cx - (r * 0.64f), cy + (r * 0.64f), cx + (r * 0.64f), cy - (r * 0.64f), strokePaint);
                    canvas.DrawCircle(cx - (r * 0.64f), cy + (r * 0.64f), 2.1f, fillPaint);
                    canvas.DrawCircle(cx + (r * 0.64f), cy - (r * 0.64f), 2.1f, fillPaint);
                }
                break;

            case ToolKind.Arrow:
                {
                    canvas.DrawLine(cx - (r * 0.68f), cy + (r * 0.68f), cx + (r * 0.62f), cy - (r * 0.62f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.08f), cy - (r * 0.62f), cx + (r * 0.62f), cy - (r * 0.62f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.62f), cy - (r * 0.08f), cx + (r * 0.62f), cy - (r * 0.62f), strokePaint);
                }
                break;

            case ToolKind.Rectangle:
                {
                    SKRect shape = new(cx - (r * 0.72f), cy - (r * 0.56f), cx + (r * 0.72f), cy + (r * 0.56f));
                    canvas.DrawRoundRect(shape, 3.0f, 3.0f, strokePaint);
                }
                break;

            case ToolKind.Ellipse:
                {
                    SKRect oval = new(cx - (r * 0.74f), cy - (r * 0.58f), cx + (r * 0.74f), cy + (r * 0.58f));
                    canvas.DrawOval(oval, strokePaint);
                }
                break;

            case ToolKind.Eraser:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.24f), cy + (r * 0.64f));
                    builder.LineTo(cx - (r * 0.72f), cy + (r * 0.16f));
                    builder.LineTo(cx - (r * 0.30f), cy - (r * 0.26f));
                    builder.LineTo(cx + (r * 0.26f), cy + (r * 0.30f));
                    builder.LineTo(cx + (r * 0.04f), cy + (r * 0.64f));
                    builder.Close();

                    using SKPath tipFill = builder.Detach();
                    fillPaint.Color = color.WithAlpha((byte)(color.Alpha * 0.26f));
                    canvas.DrawPath(tipFill, fillPaint);

                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.24f), cy + (r * 0.64f));
                    builder.LineTo(cx - (r * 0.72f), cy + (r * 0.16f));
                    builder.LineTo(cx + (r * 0.14f), cy - (r * 0.70f));
                    builder.LineTo(cx + (r * 0.72f), cy - (r * 0.12f));
                    builder.LineTo(cx + (r * 0.06f), cy + (r * 0.64f));
                    builder.Close();

                    using SKPath eraserPath = builder.Detach();
                    canvas.DrawPath(eraserPath, strokePaint);
                    canvas.DrawLine(cx - (r * 0.30f), cy - (r * 0.26f), cx + (r * 0.26f), cy + (r * 0.30f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.24f), cy + (r * 0.64f), cx + (r * 0.72f), cy + (r * 0.64f), strokePaint);
                }
                break;
        }
    }

    public static void DrawActionIcon(SKCanvas canvas,
                                      ActionIcon icon,
                                      SKRect bounds,
                                      SKColor color,
                                      SKPaint strokePaint,
                                      SKPaint fillPaint,
                                      SKPathBuilder builder,
                                      bool isFilled = false)
    {
        float cx = bounds.MidX;
        float cy = bounds.MidY;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.44f;

        strokePaint.Color = color;
        strokePaint.StrokeWidth = 1.7f;
        strokePaint.StrokeCap = SKStrokeCap.Round;
        strokePaint.StrokeJoin = SKStrokeJoin.Round;

        fillPaint.Color = color;

        switch (icon)
        {
            case ActionIcon.Undo:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.66f), cy - (r * 0.14f));
                    builder.LineTo(cx + (r * 0.24f), cy - (r * 0.14f));
                    builder.QuadTo(cx + (r * 0.70f), cy - (r * 0.14f), cx + (r * 0.70f), cy + (r * 0.30f));
                    builder.QuadTo(cx + (r * 0.70f), cy + (r * 0.68f), cx + (r * 0.24f), cy + (r * 0.68f));
                    builder.LineTo(cx - (r * 0.14f), cy + (r * 0.68f));

                    using SKPath arc = builder.Detach();
                    canvas.DrawPath(arc, strokePaint);
                    canvas.DrawLine(cx - (r * 0.66f), cy - (r * 0.14f), cx - (r * 0.32f), cy - (r * 0.50f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.66f), cy - (r * 0.14f), cx - (r * 0.32f), cy + (r * 0.22f), strokePaint);
                }
                break;

            case ActionIcon.Redo:
                {
                    builder.Reset();
                    builder.MoveTo(cx + (r * 0.66f), cy - (r * 0.14f));
                    builder.LineTo(cx - (r * 0.24f), cy - (r * 0.14f));
                    builder.QuadTo(cx - (r * 0.70f), cy - (r * 0.14f), cx - (r * 0.70f), cy + (r * 0.30f));
                    builder.QuadTo(cx - (r * 0.70f), cy + (r * 0.68f), cx - (r * 0.24f), cy + (r * 0.68f));
                    builder.LineTo(cx + (r * 0.14f), cy + (r * 0.68f));

                    using SKPath arc = builder.Detach();
                    canvas.DrawPath(arc, strokePaint);
                    canvas.DrawLine(cx + (r * 0.66f), cy - (r * 0.14f), cx + (r * 0.32f), cy - (r * 0.50f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.66f), cy - (r * 0.14f), cx + (r * 0.32f), cy + (r * 0.22f), strokePaint);
                }
                break;

            case ActionIcon.Theme:
                {
                    float coreRadius = r * 0.43f;
                    SKRect coreRect = new(cx - coreRadius, cy - coreRadius, cx + coreRadius, cy + coreRadius);

                    builder.Reset();
                    builder.AddArc(coreRect, 90.0f, 180.0f);
                    builder.Close();

                    using SKPath halfFill = builder.Detach();
                    canvas.DrawPath(halfFill, fillPaint);

                    strokePaint.StrokeWidth = 1.55f;
                    canvas.DrawCircle(cx, cy, coreRadius, strokePaint);

                    float innerRay = r * 0.68f;
                    float outerRay = r * 0.88f;

                    for (int i = 0; i < 8; i++)
                    {
                        float angle = (MathF.PI * 0.25f) * i;
                        float cos = MathF.Cos(angle);
                        float sin = MathF.Sin(angle);

                        canvas.DrawLine(cx + (cos * innerRay), cy + (sin * innerRay), cx + (cos * outerRay), cy + (sin * outerRay), strokePaint);
                    }
                }
                break;

            case ActionIcon.Export:
                {
                    canvas.DrawLine(cx, cy - (r * 0.72f), cx, cy + (r * 0.24f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.34f), cy - (r * 0.10f), cx, cy + (r * 0.24f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.34f), cy - (r * 0.10f), cx, cy + (r * 0.24f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.70f), cy + (r * 0.34f), cx - (r * 0.70f), cy + (r * 0.70f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.70f), cy + (r * 0.70f), cx + (r * 0.70f), cy + (r * 0.70f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.70f), cy + (r * 0.70f), cx + (r * 0.70f), cy + (r * 0.34f), strokePaint);
                }
                break;

            case ActionIcon.Clear:
            case ActionIcon.Trash:
                {
                    canvas.DrawLine(cx - (r * 0.68f), cy - (r * 0.44f), cx + (r * 0.68f), cy - (r * 0.44f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.26f), cy - (r * 0.70f), cx + (r * 0.26f), cy - (r * 0.70f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.50f), cy - (r * 0.44f), cx - (r * 0.40f), cy + (r * 0.70f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.40f), cy + (r * 0.70f), cx + (r * 0.40f), cy + (r * 0.70f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.40f), cy + (r * 0.70f), cx + (r * 0.50f), cy - (r * 0.44f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.16f), cy - (r * 0.12f), cx - (r * 0.14f), cy + (r * 0.42f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.16f), cy - (r * 0.12f), cx + (r * 0.14f), cy + (r * 0.42f), strokePaint);
                }
                break;

            case ActionIcon.Fit:
                {
                    float outer = r * 0.68f;
                    float arm = r * 0.30f;

                    canvas.DrawLine(cx - outer, cy - outer + arm, cx - outer, cy - outer, strokePaint);
                    canvas.DrawLine(cx - outer, cy - outer, cx - outer + arm, cy - outer, strokePaint);
                    canvas.DrawLine(cx + outer - arm, cy - outer, cx + outer, cy - outer, strokePaint);
                    canvas.DrawLine(cx + outer, cy - outer, cx + outer, cy - outer + arm, strokePaint);
                    canvas.DrawLine(cx - outer, cy + outer - arm, cx - outer, cy + outer, strokePaint);
                    canvas.DrawLine(cx - outer, cy + outer, cx - outer + arm, cy + outer, strokePaint);
                    canvas.DrawLine(cx + outer - arm, cy + outer, cx + outer, cy + outer, strokePaint);
                    canvas.DrawLine(cx + outer, cy + outer, cx + outer, cy + outer - arm, strokePaint);
                    canvas.DrawCircle(cx, cy, 1.8f, fillPaint);
                }
                break;

            case ActionIcon.Duplicate:
                {
                    SKRect front = new(cx - (r * 0.22f), cy - (r * 0.22f), cx + (r * 0.68f), cy + (r * 0.68f));
                    canvas.DrawRoundRect(front, 2.0f, 2.0f, strokePaint);
                    canvas.DrawLine(cx - (r * 0.68f), cy + (r * 0.22f), cx - (r * 0.68f), cy - (r * 0.68f), strokePaint);
                    canvas.DrawLine(cx - (r * 0.68f), cy - (r * 0.68f), cx + (r * 0.22f), cy - (r * 0.68f), strokePaint);
                }
                break;

            case ActionIcon.PartialErase:
                {
                    canvas.DrawLine(cx - (r * 0.74f), cy + (r * 0.34f), cx - (r * 0.38f), cy + (r * 0.08f), strokePaint);
                    canvas.DrawLine(cx + (r * 0.38f), cy - (r * 0.08f), cx + (r * 0.74f), cy - (r * 0.34f), strokePaint);

                    strokePaint.StrokeWidth = 1.45f;
                    canvas.DrawCircle(cx, cy, r * 0.32f, strokePaint);
                }
                break;

            case ActionIcon.StrokeErase:
                {
                    builder.Reset();
                    builder.MoveTo(cx - (r * 0.74f), cy + (r * 0.30f));
                    builder.QuadTo(cx - (r * 0.16f), cy - (r * 0.66f), cx + (r * 0.66f), cy - (r * 0.34f));

                    using SKPath wave = builder.Detach();
                    canvas.DrawPath(wave, strokePaint);

                    float crossX = cx + (r * 0.34f);
                    float crossY = cy + (r * 0.36f);
                    float crossHalf = r * 0.28f;

                    canvas.DrawLine(crossX - crossHalf, crossY - crossHalf, crossX + crossHalf, crossY + crossHalf, strokePaint);
                    canvas.DrawLine(crossX + crossHalf, crossY - crossHalf, crossX - crossHalf, crossY + crossHalf, strokePaint);
                }
                break;

            case ActionIcon.ShapeFill:
                {
                    SKRect box = new(cx - (r * 0.64f), cy - (r * 0.64f), cx + (r * 0.64f), cy + (r * 0.64f));

                    if (isFilled)
                    {
                        fillPaint.Color = color.WithAlpha((byte)(color.Alpha * 0.35f));
                        canvas.DrawRoundRect(box, 3.0f, 3.0f, fillPaint);
                    }

                    canvas.DrawRoundRect(box, 3.0f, 3.0f, strokePaint);
                }
                break;
        }
    }
}
