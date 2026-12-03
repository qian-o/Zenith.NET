using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Helpers;

internal static class ThemeHelper
{
    public static readonly SKColor[] InkColors =
    [
        new(248, 250, 252),
        new(30, 41, 59),
        new(239, 68, 68),
        new(245, 158, 11),
        new(16, 185, 129),
        new(14, 165, 233),
        new(59, 130, 246),
        new(139, 92, 246)
    ];

    private static readonly CanvasTheme DarkTheme = new()
    {
        Surface = new(27, 31, 42, 238),
        Elevated = new(34, 39, 52, 248),
        Border = new(255, 255, 255, 28),
        Divider = new(255, 255, 255, 20),
        Hover = new(255, 255, 255, 18),
        ActivePill = new(59, 130, 246),
        ActivePillSubtle = new(59, 130, 246, 46),
        Accent = new(96, 165, 250),
        AccentFill = new(59, 130, 246, 32),
        OnActivePill = new(255, 255, 255),
        TextPrimary = new(241, 245, 249),
        TextSecondary = new(148, 163, 184),
        TextDisabled = new(78, 88, 108),
        Danger = new(244, 63, 94),
        StatusDot = new(16, 185, 129),
        Shadow = new(0, 0, 0, 105),
        IsLight = false
    };

    private static readonly CanvasTheme LightTheme = new()
    {
        Surface = new(255, 255, 255, 244),
        Elevated = new(255, 255, 255, 252),
        Border = new(15, 23, 42, 24),
        Divider = new(15, 23, 42, 18),
        Hover = new(15, 23, 42, 12),
        ActivePill = new(37, 99, 235),
        ActivePillSubtle = new(37, 99, 235, 26),
        Accent = new(37, 99, 235),
        AccentFill = new(37, 99, 235, 22),
        OnActivePill = new(255, 255, 255),
        TextPrimary = new(24, 32, 48),
        TextSecondary = new(100, 116, 139),
        TextDisabled = new(186, 196, 210),
        Danger = new(225, 29, 72),
        StatusDot = new(16, 185, 129),
        Shadow = new(15, 23, 42, 34),
        IsLight = true
    };

    public static SKColor GetInkColor(int index)
    {
        return InkColors[Math.Clamp(index, 0, InkColors.Length - 1)];
    }

    public static ref readonly CanvasTheme GetTheme(BackgroundStyle style)
    {
        if (style is BackgroundStyle.LightGrid or BackgroundStyle.WarmPaper)
        {
            return ref LightTheme;
        }

        return ref DarkTheme;
    }

    public static string GetBackgroundName(BackgroundStyle style)
    {
        return style switch
        {
            BackgroundStyle.DarkGrid => "Dark Grid",

            BackgroundStyle.DarkDots => "Dot Matrix",

            BackgroundStyle.Blueprint => "Blueprint",

            BackgroundStyle.LightGrid => "Light Grid",

            BackgroundStyle.WarmPaper => "Warm Paper",

            BackgroundStyle.BlankDark => "Pure Dark",

            _ => "Dark Grid"
        };
    }

    public static (SKColor Surface, SKColor MinorLine, SKColor MajorLine, SKColor AccentLine, bool IsLightSurface) GetBackgroundColors(BackgroundStyle style)
    {
        return style switch
        {
            BackgroundStyle.DarkGrid => (new(20, 22, 28), new(30, 34, 43), new(42, 47, 60), new(56, 66, 86), false),

            BackgroundStyle.DarkDots => (new(20, 22, 28), new(58, 65, 82), new(78, 88, 110), new(96, 165, 250, 90), false),

            BackgroundStyle.Blueprint => (new(15, 31, 54), new(25, 52, 88), new(38, 78, 128), new(74, 144, 217, 130), false),

            BackgroundStyle.LightGrid => (new(248, 250, 252), new(226, 232, 240), new(203, 213, 225), new(148, 163, 184), true),

            BackgroundStyle.WarmPaper => (new(246, 242, 233), new(224, 217, 202), new(208, 198, 180), new(228, 148, 148, 160), true),

            BackgroundStyle.BlankDark => (new(18, 20, 26), SKColor.Empty, SKColor.Empty, SKColor.Empty, false),

            _ => (new(20, 22, 28), new(30, 34, 43), new(42, 47, 60), new(56, 66, 86), false)
        };
    }
}
