using SkiaSharp;

namespace InkCanvas.Models;

internal struct BrushSettings
{
    public const int SizePresetCount = 4;
    public const float StrokeEraserScreenRadius = 10.0f;

    private static readonly SKColor[] InkPalette = [new(248, 250, 252), new(30, 41, 59), new(239, 68, 68), new(245, 158, 11), new(16, 185, 129), new(14, 165, 233), new(59, 130, 246), new(139, 92, 246)];
    private static readonly float[] StrokeWidths = [2.5f, 4.5f, 8.0f, 14.0f];
    private static readonly float[] HighlighterWidths = [16.0f, 26.0f, 38.0f, 52.0f];
    private static readonly float[] EraserRadii = [12.0f, 22.0f, 36.0f, 54.0f];

    public int ColorIndex;

    public int StrokeSizeIndex;

    public int HighlighterSizeIndex;

    public int EraserSizeIndex;

    public EraserMode EraserMode;

    public bool IsShapeFilled;

    public static ReadOnlySpan<SKColor> Palette => InkPalette;

    public static int PaletteCount => InkPalette.Length;

    public readonly float EraserRadius => EraserRadii[Math.Clamp(EraserSizeIndex, 0, SizePresetCount - 1)];

    public readonly int GetSizeIndex(ToolKind tool)
    {
        return tool switch
        {
            ToolKind.Highlighter => HighlighterSizeIndex,

            ToolKind.Eraser => EraserSizeIndex,

            _ => StrokeSizeIndex
        };
    }

    public void SetSizeIndex(ToolKind tool, int index)
    {
        int clamped = Math.Clamp(index, 0, SizePresetCount - 1);

        switch (tool)
        {
            case ToolKind.Highlighter:
                HighlighterSizeIndex = clamped;
                break;

            case ToolKind.Eraser:
                EraserSizeIndex = clamped;
                break;

            default:
                StrokeSizeIndex = clamped;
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

    public static SKColor GetInkColor(int index)
    {
        return InkPalette[Math.Clamp(index, 0, InkPalette.Length - 1)];
    }

    public static bool IsLightBackground(BackgroundStyle style)
    {
        return style is BackgroundStyle.LightGrid or BackgroundStyle.WarmPaper;
    }

    public static SKColor ResolveInkColor(ToolKind tool, SKColor baseColor)
    {
        if (tool is ToolKind.Highlighter)
        {
            return baseColor.WithAlpha(88);
        }

        return baseColor;
    }

    public static float GetPresetWidth(ToolKind tool, int index)
    {
        int clamped = Math.Clamp(index, 0, SizePresetCount - 1);

        return tool switch
        {
            ToolKind.Highlighter => HighlighterWidths[clamped],

            ToolKind.Eraser => EraserRadii[clamped],

            _ => StrokeWidths[clamped]
        };
    }

    public static BrushSettings Default()
    {
        return new()
        {
            ColorIndex = 0,
            StrokeSizeIndex = 1,
            HighlighterSizeIndex = 1,
            EraserSizeIndex = 1,
            EraserMode = EraserMode.Partial,
            IsShapeFilled = false
        };
    }
}
