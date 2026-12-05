using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Helpers;

internal static class BackgroundHelper
{
    private const float BaseSpacing = 32.0f;
    private const int MajorInterval = 4;

    public static void ClearSurface(SKCanvas canvas, BackgroundStyle style)
    {
        (SKColor surface, _, _, _, _) = ThemeHelper.GetBackgroundColors(style);

        canvas.Clear(surface);
    }

    public static void DrawPattern(SKCanvas canvas,
                                   BackgroundStyle style,
                                   SKPoint pan,
                                   float zoom,
                                   float logicalWidth,
                                   float logicalHeight,
                                   SKPaint fillPaint,
                                   SKPaint strokePaint)
    {
        if (style is BackgroundStyle.BlankDark || zoom <= 0.001f)
        {
            return;
        }

        (_, SKColor minorLine, SKColor majorLine, SKColor accentLine, _) = ThemeHelper.GetBackgroundColors(style);

        float worldStep = BaseSpacing;
        while ((worldStep * zoom) < 16.0f)
        {
            worldStep *= 2.0f;
        }

        while ((worldStep * zoom) > 96.0f)
        {
            worldStep *= 0.5f;
        }

        float leftWorld = -pan.X / zoom;
        float topWorld = -pan.Y / zoom;
        float rightWorld = (logicalWidth - pan.X) / zoom;
        float bottomWorld = (logicalHeight - pan.Y) / zoom;

        int firstCol = (int)MathF.Floor(leftWorld / worldStep);
        int lastCol = (int)MathF.Ceiling(rightWorld / worldStep);
        int firstRow = (int)MathF.Floor(topWorld / worldStep);
        int lastRow = (int)MathF.Ceiling(bottomWorld / worldStep);

        switch (style)
        {
            case BackgroundStyle.DarkDots:
                DrawDots(canvas, pan, zoom, worldStep, firstCol, lastCol, firstRow, lastRow, minorLine, majorLine, accentLine, fillPaint);
                break;

            case BackgroundStyle.WarmPaper:
                DrawWarmPaper(canvas, pan, zoom, logicalWidth, logicalHeight, worldStep, firstRow, lastRow, minorLine, accentLine, strokePaint);
                break;

            default:
                DrawGrid(canvas, pan, zoom, logicalWidth, logicalHeight, worldStep, firstCol, lastCol, firstRow, lastRow, minorLine, majorLine, accentLine, strokePaint);
                break;
        }
    }

    private static void DrawGrid(SKCanvas canvas,
                                 SKPoint pan,
                                 float zoom,
                                 float logicalWidth,
                                 float logicalHeight,
                                 float worldStep,
                                 int firstCol,
                                 int lastCol,
                                 int firstRow,
                                 int lastRow,
                                 SKColor minorLine,
                                 SKColor majorLine,
                                 SKColor accentLine,
                                 SKPaint strokePaint)
    {
        strokePaint.StrokeWidth = 1.0f;

        for (int col = firstCol; col <= lastCol; col++)
        {
            float screenX = (col * worldStep * zoom) + pan.X;

            if (col is 0)
            {
                strokePaint.Color = accentLine;
            }
            else if ((col % MajorInterval) is 0)
            {
                strokePaint.Color = majorLine;
            }
            else
            {
                strokePaint.Color = minorLine;
            }

            canvas.DrawLine(screenX, 0.0f, screenX, logicalHeight, strokePaint);
        }

        for (int row = firstRow; row <= lastRow; row++)
        {
            float screenY = (row * worldStep * zoom) + pan.Y;

            if (row is 0)
            {
                strokePaint.Color = accentLine;
            }
            else if ((row % MajorInterval) is 0)
            {
                strokePaint.Color = majorLine;
            }
            else
            {
                strokePaint.Color = minorLine;
            }

            canvas.DrawLine(0.0f, screenY, logicalWidth, screenY, strokePaint);
        }
    }

    private static void DrawDots(SKCanvas canvas,
                                 SKPoint pan,
                                 float zoom,
                                 float worldStep,
                                 int firstCol,
                                 int lastCol,
                                 int firstRow,
                                 int lastRow,
                                 SKColor minorDot,
                                 SKColor majorDot,
                                 SKColor originDot,
                                 SKPaint fillPaint)
    {
        for (int row = firstRow; row <= lastRow; row++)
        {
            float screenY = (row * worldStep * zoom) + pan.Y;
            bool isMajorRow = (row % MajorInterval) is 0;

            for (int col = firstCol; col <= lastCol; col++)
            {
                float screenX = (col * worldStep * zoom) + pan.X;
                bool isOrigin = row is 0 && col is 0;
                bool isMajor = isMajorRow && ((col % MajorInterval) is 0);

                if (isOrigin)
                {
                    fillPaint.Color = originDot;
                    canvas.DrawCircle(screenX, screenY, 2.15f, fillPaint);
                }
                else
                {
                    fillPaint.Color = isMajor ? majorDot : minorDot;
                    canvas.DrawCircle(screenX, screenY, isMajor ? 1.75f : 1.15f, fillPaint);
                }
            }
        }
    }

    private static void DrawWarmPaper(SKCanvas canvas,
                                      SKPoint pan,
                                      float zoom,
                                      float logicalWidth,
                                      float logicalHeight,
                                      float worldStep,
                                      int firstRow,
                                      int lastRow,
                                      SKColor lineColor,
                                      SKColor marginColor,
                                      SKPaint strokePaint)
    {
        strokePaint.Color = lineColor;
        strokePaint.StrokeWidth = 1.0f;

        for (int row = firstRow; row <= lastRow; row++)
        {
            float screenY = (row * worldStep * zoom) + pan.Y;
            canvas.DrawLine(0.0f, screenY, logicalWidth, screenY, strokePaint);
        }

        float marginScreenX = (120.0f * zoom) + pan.X;
        if (marginScreenX >= -2.0f && marginScreenX <= logicalWidth + 2.0f)
        {
            strokePaint.Color = marginColor;
            strokePaint.StrokeWidth = 1.25f;
            canvas.DrawLine(marginScreenX, 0.0f, marginScreenX, logicalHeight, strokePaint);
        }
    }
}
