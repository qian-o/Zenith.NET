using SkiaSharp;

namespace InkCanvas.Models;

internal readonly struct CanvasTheme
{
    public SKColor Surface { get; init; }

    public SKColor Elevated { get; init; }

    public SKColor SurfaceHighlight { get; init; }

    public SKColor Border { get; init; }

    public SKColor Divider { get; init; }

    public SKColor Hover { get; init; }

    public SKColor ActivePill { get; init; }

    public SKColor ActivePillSubtle { get; init; }

    public SKColor Accent { get; init; }

    public SKColor AccentFill { get; init; }

    public SKColor OnActivePill { get; init; }

    public SKColor TextPrimary { get; init; }

    public SKColor TextSecondary { get; init; }

    public SKColor TextDisabled { get; init; }

    public SKColor Danger { get; init; }

    public SKColor StatusDot { get; init; }

    public SKColor Shadow { get; init; }

    public bool IsLight { get; init; }
}
