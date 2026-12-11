using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Helpers;

internal static class ExportHelper
{
    public static string ExportPng(CanvasDocument document, CanvasViewport viewport)
    {
        int width = Math.Max(1, (int)App.PhysicalWidth);
        int height = Math.Max(1, (int)App.PhysicalHeight);

        using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        SKCanvas canvas = surface.Canvas;

        using SKPaint fillPaint = new() { IsAntialias = true };
        using SKPaint strokePaint = new()
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke
        };

        BackgroundHelper.ClearSurface(canvas, document.Background);

        canvas.Save();
        canvas.Scale(App.DpiScale.X, App.DpiScale.Y);

        BackgroundHelper.DrawPattern(canvas, document.Background, viewport.Pan, viewport.Zoom, App.LogicalWidth, App.LogicalHeight, fillPaint, strokePaint);

        SKRect visibleWorldBounds = viewport.GetVisibleWorldBounds();

        canvas.Save();
        canvas.Translate(viewport.Pan.X, viewport.Pan.Y);
        canvas.Scale(viewport.Zoom, viewport.Zoom);

        IReadOnlyList<InkStroke> strokes = document.Strokes;
        for (int layer = 0; layer < 2; layer++)
        {
            bool drawHighlighters = layer is 0;

            for (int i = 0; i < strokes.Count; i++)
            {
                InkStroke stroke = strokes[i];
                if (stroke.IsHighlighter == drawHighlighters && !stroke.Bounds.IsEmpty && stroke.Bounds.IntersectsWith(visibleWorldBounds))
                {
                    RenderHelper.DrawStroke(canvas, stroke, fillPaint, strokePaint);
                }
            }
        }

        canvas.Restore();
        canvas.Restore();

        string exportDirectory = Path.Combine(AppContext.BaseDirectory, "Exports");
        Directory.CreateDirectory(exportDirectory);

        string fileName = $"InkCanvas-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
        string fullPath = Path.Combine(exportDirectory, fileName);

        using SKImage image = surface.Snapshot();
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        using FileStream stream = File.Create(fullPath);

        data.SaveTo(stream);

        return fileName;
    }
}
