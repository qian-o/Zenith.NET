using SkiaSharp;

namespace InkCanvas.Models;

internal struct BrushSettings
{
    public const int SizePresetCount = 4;

    private static readonly float[] PenWidths = [2.5f, 4.5f, 8.5f, 15.0f];
    private static readonly float[] MarkerWidths = [3.0f, 6.0f, 11.0f, 18.0f];
    private static readonly float[] HighlighterWidths = [14.0f, 24.0f, 36.0f, 50.0f];
    private static readonly float[] ShapeWidths = [2.0f, 3.5f, 6.5f, 11.0f];
    private static readonly float[] EraserRadii = [12.0f, 22.0f, 36.0f, 54.0f];

    public int ColorIndex;

    public int PenSizeIndex;

    public int MarkerSizeIndex;

    public int HighlighterSizeIndex;

    public int ShapeSizeIndex;

    public int EraserSizeIndex;

    public EraserMode EraserMode;

    public bool IsShapeFilled;

    public readonly float EraserRadius => EraserRadii[Math.Clamp(EraserSizeIndex, 0, SizePresetCount - 1)];

    public readonly int GetSizeIndex(ToolKind tool)
    {
        return tool switch
        {
            ToolKind.Pen => PenSizeIndex,

            ToolKind.Marker => MarkerSizeIndex,

            ToolKind.Highlighter => HighlighterSizeIndex,

            ToolKind.Line or
            ToolKind.Arrow or
            ToolKind.Rectangle or
            ToolKind.Ellipse => ShapeSizeIndex,

            ToolKind.Eraser => EraserSizeIndex,

            _ => PenSizeIndex
        };
    }

    public void SetSizeIndex(ToolKind tool, int index)
    {
        int clamped = Math.Clamp(index, 0, SizePresetCount - 1);

        switch (tool)
        {
            case ToolKind.Pen:
                PenSizeIndex = clamped;
                break;

            case ToolKind.Marker:
                MarkerSizeIndex = clamped;
                break;

            case ToolKind.Highlighter:
                HighlighterSizeIndex = clamped;
                break;

            case ToolKind.Line:
            case ToolKind.Arrow:
            case ToolKind.Rectangle:
            case ToolKind.Ellipse:
                ShapeSizeIndex = clamped;
                break;

            case ToolKind.Eraser:
                EraserSizeIndex = clamped;
                break;
        }
    }

    public void StepSizeIndex(ToolKind tool, int delta)
    {
        SetSizeIndex(tool, GetSizeIndex(tool) + delta);
    }

    public readonly float GetStrokeWidth(ToolKind tool)
    {
        return GetPresetWidth(tool, GetSizeIndex(tool));
    }

    public readonly SKColor ResolveInkColor(ToolKind tool, SKColor baseColor)
    {
        if (tool is ToolKind.Highlighter)
        {
            return baseColor.WithAlpha(96);
        }

        return baseColor;
    }

    public static float GetPresetWidth(ToolKind tool, int index)
    {
        int clamped = Math.Clamp(index, 0, SizePresetCount - 1);

        return tool switch
        {
            ToolKind.Pen => PenWidths[clamped],

            ToolKind.Marker => MarkerWidths[clamped],

            ToolKind.Highlighter => HighlighterWidths[clamped],

            ToolKind.Line or
            ToolKind.Arrow or
            ToolKind.Rectangle or
            ToolKind.Ellipse => ShapeWidths[clamped],

            ToolKind.Eraser => EraserRadii[clamped],

            _ => PenWidths[clamped]
        };
    }

    public static BrushSettings Default()
    {
        return new()
        {
            ColorIndex = 0,
            PenSizeIndex = 1,
            MarkerSizeIndex = 1,
            HighlighterSizeIndex = 1,
            ShapeSizeIndex = 1,
            EraserSizeIndex = 1,
            EraserMode = EraserMode.Partial,
            IsShapeFilled = false
        };
    }
}
