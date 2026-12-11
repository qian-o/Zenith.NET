using InkCanvas.Handlers;
using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Passes;

internal class OverlayPass : DisposableObject
{
    private static readonly float[] BrushDotRadii = [2.4f, 4.0f, 5.8f, 7.6f];
    private static readonly float[] EraserDotRadii = [3.0f, 4.6f, 6.2f, 8.0f];

    private readonly SKPaint fillPaint = new() { IsAntialias = true };
    private readonly SKPaint textPaint = new() { IsAntialias = true };
    private readonly SKPathBuilder iconBuilder = new();
    private readonly SKFont labelFont;
    private readonly SKFont smallFont;
    private readonly float labelTextOffsetY;
    private readonly float smallTextOffsetY;
    private readonly SKPaint strokePaint = new()
    {
        IsAntialias = true,
        Style = SKPaintStyle.Stroke
    };

    private int cachedFps = -1;
    private string fpsText = string.Empty;
    private int cachedZoomPercent = -1;
    private string zoomText = string.Empty;

    public OverlayPass()
    {
        string family;
        if (OperatingSystem.IsWindows())
        {
            family = "Segoe UI";
        }
        else if (OperatingSystem.IsMacOS())
        {
            family = "SF Pro Text";
        }
        else
        {
            family = "Noto Sans";
        }

        using SKTypeface regular = SKTypeface.FromFamilyName(family, SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);

        labelFont = new(regular, 12.0f)
        {
            Subpixel = true,
            Edging = SKFontEdging.SubpixelAntialias,
            Hinting = SKFontHinting.Slight
        };

        smallFont = new(regular, 10.5f)
        {
            Subpixel = true,
            Edging = SKFontEdging.SubpixelAntialias,
            Hinting = SKFontHinting.Slight
        };

        labelFont.GetFontMetrics(out SKFontMetrics labelMetrics);
        labelTextOffsetY = -((labelMetrics.Ascent + labelMetrics.Descent) * 0.5f);

        smallFont.GetFontMetrics(out SKFontMetrics smallMetrics);
        smallTextOffsetY = -((smallMetrics.Ascent + smallMetrics.Descent) * 0.5f);

        TelemetryStatsWidth = labelFont.MeasureText($"{App.Context.GraphicsApi} · 999 FPS");
    }

    public float TelemetryStatsWidth { get; }

    public void Draw(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, double framesPerSecond, in CanvasTheme theme)
    {
        DrawTelemetryPill(canvas, overlay, framesPerSecond, in theme);
        DrawQuickActions(canvas, workspace, overlay, in theme);
        DrawPrimaryDock(canvas, workspace, overlay, in theme);

        if (!overlay.StyleBarRect.IsEmpty && overlay.StyleBarAlpha > 0.01f)
        {
            DrawStyleBar(canvas, workspace, overlay, in theme);
        }

        DrawZoomBar(canvas, workspace, overlay, in theme);

        if (!overlay.ThemePopoverRect.IsEmpty && overlay.ThemePopoverAlpha > 0.01f)
        {
            DrawThemePopover(canvas, workspace, overlay, in theme);
        }

        if (overlay.ShowTooltip && overlay.HoveredTooltipText is not null)
        {
            DrawTooltip(canvas, overlay.HoveredTooltipText, overlay.HoveredAnchorRect, in theme);
        }

        if (overlay.ToastMessage is not null && overlay.ToastAlphaFactor > 0.0f)
        {
            DrawToast(canvas, overlay.ToastMessage, overlay.ToastAlphaFactor, in theme);
        }
    }

    protected override void Destroy()
    {
        smallFont?.Dispose();
        labelFont?.Dispose();
        strokePaint?.Dispose();
        iconBuilder?.Dispose();
        textPaint?.Dispose();
        fillPaint?.Dispose();
    }

    private void DrawCapsule(SKCanvas canvas, SKRect rect, float radius, in CanvasTheme theme, bool elevated = false, float alphaFactor = 1.0f)
    {
        // Multi-ring translucent geometry replaces SKImageFilter drop shadows to keep rendering single-pass on D3D12.
        float shadowScale = (elevated ? 1.18f : 1.0f) * alphaFactor;

        fillPaint.Color = ModulateAlpha(theme.Shadow, 0.16f * shadowScale);
        canvas.DrawRoundRect(new(rect.Left - 3.0f, rect.Top + 1.0f, rect.Right + 3.0f, rect.Bottom + 7.5f), radius + 3.0f, radius + 3.0f, fillPaint);

        fillPaint.Color = ModulateAlpha(theme.Shadow, 0.28f * shadowScale);
        canvas.DrawRoundRect(new(rect.Left - 1.5f, rect.Top + 1.5f, rect.Right + 1.5f, rect.Bottom + 5.0f), radius + 1.5f, radius + 1.5f, fillPaint);

        fillPaint.Color = ModulateAlpha(theme.Shadow, 0.42f * shadowScale);
        canvas.DrawRoundRect(new(rect.Left - 0.5f, rect.Top + 1.0f, rect.Right + 0.5f, rect.Bottom + 2.5f), radius + 0.5f, radius + 0.5f, fillPaint);

        fillPaint.Color = ModulateAlpha(elevated ? theme.Elevated : theme.Surface, alphaFactor);
        canvas.DrawRoundRect(rect, radius, radius, fillPaint);

        SKRect innerRect = SKRect.Inflate(rect, -1.0f, -1.0f);
        float innerRadius = MathF.Max(0.0f, radius - 1.0f);
        strokePaint.Color = ModulateAlpha(theme.SurfaceHighlight, alphaFactor);
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(innerRect, innerRadius, innerRadius, strokePaint);

        strokePaint.Color = ModulateAlpha(theme.Border, alphaFactor);
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(rect, radius, radius, strokePaint);
    }

    private void DrawTelemetryPill(SKCanvas canvas, OverlayHandler overlay, double framesPerSecond, in CanvasTheme theme)
    {
        SKRect telemetryRect = overlay.TelemetryRect;

        DrawCapsule(canvas, telemetryRect, 11.0f, in theme);

        fillPaint.Color = theme.StatusDot;
        canvas.DrawCircle(telemetryRect.Left + 13.0f, telemetryRect.MidY, 3.2f, fillPaint);

        int fps = (int)Math.Round(framesPerSecond);
        if (fps != cachedFps)
        {
            cachedFps = fps;
            fpsText = $"{App.Context.GraphicsApi} · {fps} FPS";
        }

        textPaint.Color = theme.TextSecondary;
        canvas.DrawText(fpsText, telemetryRect.Left + 24.0f, telemetryRect.MidY + labelTextOffsetY, SKTextAlign.Left, labelFont, textPaint);
    }

    private void DrawQuickActions(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect quickActionsRect = overlay.QuickActionsRect;

        DrawCapsule(canvas, quickActionsRect, 12.0f, in theme);

        DrawActionButton(canvas, overlay.UndoRect, ActionIcon.Undo, workspace.Document.CanUndo, isActive: false, isDanger: false, overlay.IsHovered(overlay.UndoRect), overlay.IsPressed(overlay.UndoRect), in theme);
        DrawActionButton(canvas, overlay.RedoRect, ActionIcon.Redo, workspace.Document.CanRedo, isActive: false, isDanger: false, overlay.IsHovered(overlay.RedoRect), overlay.IsPressed(overlay.RedoRect), in theme);
        DrawVerticalDivider(canvas, overlay.RedoRect.Right + (OverlayHandler.GroupDividerWidth * 0.5f), quickActionsRect.Top + 11.0f, quickActionsRect.Bottom - 11.0f, in theme);
        DrawActionButton(canvas, overlay.ThemeButtonRect, ActionIcon.Theme, isEnabled: true, isActive: overlay.IsThemePopoverOpen, isDanger: false, overlay.IsHovered(overlay.ThemeButtonRect), overlay.IsPressed(overlay.ThemeButtonRect), in theme);
        DrawActionButton(canvas, overlay.ClearButtonRect, ActionIcon.Clear, workspace.Document.StrokeCount > 0, isActive: false, isDanger: true, overlay.IsHovered(overlay.ClearButtonRect), overlay.IsPressed(overlay.ClearButtonRect), in theme);
        DrawActionButton(canvas, overlay.ExportButtonRect, ActionIcon.Export, isEnabled: true, isActive: false, isDanger: false, overlay.IsHovered(overlay.ExportButtonRect), overlay.IsPressed(overlay.ExportButtonRect), in theme);
    }

    private void DrawPrimaryDock(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect dockRect = overlay.DockRect;
        ReadOnlySpan<ToolKind> tools = OverlayHandler.Tools;
        ReadOnlySpan<SKRect> toolRects = overlay.ToolRects;
        ReadOnlySpan<float> toolHover = overlay.ToolHover;

        DrawCapsule(canvas, dockRect, 14.0f, in theme);

        for (int i = 0; i < tools.Length; i++)
        {
            SKRect slot = toolRects[i];
            bool isSelected = workspace.ActiveTool == tools[i];

            if (!isSelected && toolHover[i] > 0.01f)
            {
                byte hoverAlpha = (byte)Math.Clamp(MathF.Round(theme.Hover.Alpha * toolHover[i] * 1.4f), 0.0f, 255.0f);
                fillPaint.Color = theme.Hover.WithAlpha(hoverAlpha);
                canvas.DrawRoundRect(slot, 9.0f, 9.0f, fillPaint);
            }

            if (OverlayHandler.HasDockDividerAfter(i))
            {
                DrawVerticalDivider(canvas, slot.Right + (OverlayHandler.GroupDividerWidth * 0.5f), dockRect.Top + 11.0f, dockRect.Bottom - 11.0f, in theme);
            }
        }

        if (overlay.IsActivePillInitialized)
        {
            SKRect pillRect = new(overlay.ActivePillX, dockRect.Top + OverlayHandler.DockPadding, overlay.ActivePillX + OverlayHandler.DockButtonSize, dockRect.Top + OverlayHandler.DockPadding + OverlayHandler.DockButtonSize);
            fillPaint.Color = theme.ActivePill;
            canvas.DrawRoundRect(pillRect, 9.0f, 9.0f, fillPaint);
        }

        for (int i = 0; i < tools.Length; i++)
        {
            ToolKind tool = tools[i];
            SKRect slot = toolRects[i];
            bool isSelected = workspace.ActiveTool == tool;
            SKColor iconColor = isSelected ? theme.OnActivePill : theme.TextPrimary;
            SKRect iconBounds = SKRect.Inflate(slot, -7.5f, -7.5f);

            IconHelper.DrawToolIcon(canvas, tool, iconBounds, iconColor, strokePaint, fillPaint, iconBuilder);
        }
    }

    private void DrawStyleBar(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect styleBarRect = overlay.StyleBarRect;
        float alpha = overlay.StyleBarAlpha;

        canvas.Save();
        canvas.Translate(0.0f, (1.0f - alpha) * 5.0f);

        DrawCapsule(canvas, styleBarRect, 12.0f, in theme, elevated: false, alpha);

        ToolKind tool = overlay.StyleBarTool;
        if (tool is ToolKind.Eraser)
        {
            DrawActionButton(canvas, overlay.PartialModeRect, ActionIcon.PartialErase, isEnabled: true, workspace.Brush.EraserMode is EraserMode.Partial, isDanger: false, overlay.IsHovered(overlay.PartialModeRect), overlay.IsPressed(overlay.PartialModeRect), in theme, alpha);
            DrawActionButton(canvas, overlay.StrokeModeRect, ActionIcon.StrokeErase, isEnabled: true, workspace.Brush.EraserMode is EraserMode.Stroke, isDanger: false, overlay.IsHovered(overlay.StrokeModeRect), overlay.IsPressed(overlay.StrokeModeRect), in theme, alpha);

            if (overlay.ShowSizePresets)
            {
                DrawVerticalDivider(canvas, overlay.StrokeModeRect.Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
                DrawSizePresetDots(canvas, overlay, workspace.Brush.GetSizeIndex(tool), EraserDotRadii, isEraser: true, theme.TextPrimary, in theme, alpha);
            }
        }
        else if (tool is ToolKind.Select)
        {
            int selectedColor = workspace.Selection.GetUniformColorIndex(workspace.Document.Strokes, BrushSettings.Palette);
            DrawSwatches(canvas, overlay, selectedColor, in theme, alpha);

            float lastRight = overlay.SwatchRects[^1].Right;

            if (overlay.ShowSizePresets)
            {
                int selectedSize = workspace.Selection.GetUniformSizeIndex(workspace.Document.Strokes);
                SKColor dotColor = selectedColor >= 0 ? BrushSettings.GetInkColor(selectedColor) : theme.TextPrimary;

                DrawVerticalDivider(canvas, lastRight + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
                DrawSizePresetDots(canvas, overlay, selectedSize, BrushDotRadii, isEraser: false, dotColor, in theme, alpha);
                lastRight = overlay.SizePresetRects[^1].Right;
            }

            if (!overlay.ShapeFillRect.IsEmpty)
            {
                bool isFilled = workspace.Selection.AreAllFillableFilled(workspace.Document.Strokes);

                DrawVerticalDivider(canvas, lastRight + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
                DrawShapeFillButton(canvas, overlay.ShapeFillRect, isFilled, overlay.IsHovered(overlay.ShapeFillRect), overlay.IsPressed(overlay.ShapeFillRect), in theme, alpha);
                lastRight = overlay.ShapeFillRect.Right;
            }

            DrawVerticalDivider(canvas, lastRight + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
            DrawActionButton(canvas, overlay.SelectDuplicateRect, ActionIcon.Duplicate, isEnabled: true, isActive: false, isDanger: false, overlay.IsHovered(overlay.SelectDuplicateRect), overlay.IsPressed(overlay.SelectDuplicateRect), in theme, alpha);
            DrawActionButton(canvas, overlay.SelectDeleteRect, ActionIcon.Trash, isEnabled: true, isActive: false, isDanger: true, overlay.IsHovered(overlay.SelectDeleteRect), overlay.IsPressed(overlay.SelectDeleteRect), in theme, alpha);
        }
        else
        {
            DrawSwatches(canvas, overlay, workspace.Brush.ColorIndex, in theme, alpha);
            DrawVerticalDivider(canvas, overlay.SwatchRects[^1].Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);

            SKColor currentInk = BrushSettings.GetInkColor(workspace.Brush.ColorIndex);
            DrawSizePresetDots(canvas, overlay, workspace.Brush.GetSizeIndex(tool), BrushDotRadii, isEraser: false, currentInk, in theme, alpha);

            if (!overlay.ShapeFillRect.IsEmpty)
            {
                DrawVerticalDivider(canvas, overlay.SizePresetRects[^1].Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
                DrawShapeFillButton(canvas, overlay.ShapeFillRect, workspace.Brush.IsShapeFilled, overlay.IsHovered(overlay.ShapeFillRect), overlay.IsPressed(overlay.ShapeFillRect), in theme, alpha);
            }
        }

        canvas.Restore();
    }

    private void DrawSwatches(SKCanvas canvas, OverlayHandler overlay, int selectedIndex, in CanvasTheme theme, float alphaFactor)
    {
        ReadOnlySpan<SKColor> palette = BrushSettings.Palette;
        ReadOnlySpan<SKRect> swatchRects = overlay.SwatchRects;

        for (int i = 0; i < swatchRects.Length; i++)
        {
            SKRect rect = swatchRects[i];
            float baseRadius = rect.Width * 0.5f;
            bool isSelected = i == selectedIndex;
            bool isHover = !isSelected && overlay.IsHovered(SKRect.Inflate(rect, 3.0f, 3.0f));
            float radius = isHover ? baseRadius + 1.0f : baseRadius;

            fillPaint.Color = ModulateAlpha(palette[i], alphaFactor);
            canvas.DrawCircle(rect.MidX, rect.MidY, radius, fillPaint);

            bool lowContrast = (i is 0 && theme.IsLight) || (i is 1 && !theme.IsLight);
            byte borderAlpha = lowContrast ? (byte)96 : (byte)46;
            SKColor borderColor = theme.IsLight ? new(15, 23, 42, borderAlpha) : new(255, 255, 255, borderAlpha);

            strokePaint.Color = ModulateAlpha(borderColor, alphaFactor);
            strokePaint.StrokeWidth = 1.0f;
            canvas.DrawCircle(rect.MidX, rect.MidY, radius, strokePaint);

            if (isSelected)
            {
                strokePaint.Color = ModulateAlpha(theme.ActivePill, alphaFactor);
                strokePaint.StrokeWidth = 2.0f;
                canvas.DrawCircle(rect.MidX, rect.MidY, baseRadius + 3.2f, strokePaint);
            }
        }
    }

    private void DrawSizePresetDots(SKCanvas canvas,
                                    OverlayHandler overlay,
                                    int activeIndex,
                                    ReadOnlySpan<float> radii,
                                    bool isEraser,
                                    SKColor inkColor,
                                    in CanvasTheme theme,
                                    float alphaFactor)
    {
        ReadOnlySpan<SKRect> sizePresetRects = overlay.SizePresetRects;

        for (int i = 0; i < sizePresetRects.Length; i++)
        {
            SKRect slot = sizePresetRects[i];
            bool isSelected = i == activeIndex;
            bool isHover = overlay.IsHovered(slot);
            SKRect buttonRect = overlay.IsPressed(slot) ? SKRect.Inflate(slot, -0.8f, -0.8f) : slot;

            if (isSelected)
            {
                fillPaint.Color = ModulateAlpha(theme.ActivePillSubtle, alphaFactor);
                canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, fillPaint);

                strokePaint.Color = ModulateAlpha(theme.Accent.WithAlpha(110), alphaFactor);
                strokePaint.StrokeWidth = 1.0f;
                canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, strokePaint);
            }
            else if (isHover)
            {
                fillPaint.Color = ModulateAlpha(theme.Hover, alphaFactor);
                canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, fillPaint);
            }

            if (isEraser)
            {
                strokePaint.Color = ModulateAlpha(isSelected ? theme.Accent : theme.TextSecondary, alphaFactor);
                strokePaint.StrokeWidth = 1.5f;
                canvas.DrawCircle(buttonRect.MidX, buttonRect.MidY, radii[i], strokePaint);
            }
            else
            {
                fillPaint.Color = ModulateAlpha(isSelected ? inkColor : theme.TextSecondary, alphaFactor);
                canvas.DrawCircle(buttonRect.MidX, buttonRect.MidY, radii[i], fillPaint);

                if (isSelected)
                {
                    strokePaint.Color = ModulateAlpha(theme.Border, alphaFactor);
                    strokePaint.StrokeWidth = 1.0f;
                    canvas.DrawCircle(buttonRect.MidX, buttonRect.MidY, radii[i], strokePaint);
                }
            }
        }
    }

    private void DrawShapeFillButton(SKCanvas canvas,
                                     SKRect rect,
                                     bool isFilled,
                                     bool isHover,
                                     bool isPressed,
                                     in CanvasTheme theme,
                                     float alphaFactor)
    {
        SKRect buttonRect = isPressed ? SKRect.Inflate(rect, -0.8f, -0.8f) : rect;

        if (isFilled)
        {
            fillPaint.Color = ModulateAlpha(theme.ActivePillSubtle, alphaFactor);
            canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, fillPaint);

            strokePaint.Color = ModulateAlpha(theme.Accent.WithAlpha(110), alphaFactor);
            strokePaint.StrokeWidth = 1.0f;
            canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, strokePaint);
        }
        else if (isHover)
        {
            fillPaint.Color = ModulateAlpha(theme.Hover, alphaFactor);
            canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, fillPaint);
        }

        SKColor iconColor = ModulateAlpha(isFilled ? theme.Accent : theme.TextPrimary, alphaFactor);
        IconHelper.DrawActionIcon(canvas, ActionIcon.ShapeFill, SKRect.Inflate(buttonRect, -6.0f, -6.0f), iconColor, strokePaint, fillPaint, iconBuilder, isFilled);
    }

    private void DrawZoomBar(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect zoomBarRect = overlay.ZoomBarRect;

        DrawCapsule(canvas, zoomBarRect, 11.0f, in theme);

        int zoomPercent = (int)MathF.Round(workspace.Viewport.Zoom * 100.0f);
        if (zoomPercent != cachedZoomPercent)
        {
            cachedZoomPercent = zoomPercent;
            zoomText = $"{zoomPercent}%";
        }

        DrawActionButton(canvas, overlay.ZoomOutRect, ActionIcon.ZoomOut, workspace.Viewport.CanZoomOut, isActive: false, isDanger: false, overlay.IsHovered(overlay.ZoomOutRect), overlay.IsPressed(overlay.ZoomOutRect), in theme);
        DrawSmallTextButton(canvas, overlay.ZoomResetRect, zoomText, overlay.IsHovered(overlay.ZoomResetRect), overlay.IsPressed(overlay.ZoomResetRect), in theme);
        DrawActionButton(canvas, overlay.ZoomInRect, ActionIcon.ZoomIn, workspace.Viewport.CanZoomIn, isActive: false, isDanger: false, overlay.IsHovered(overlay.ZoomInRect), overlay.IsPressed(overlay.ZoomInRect), in theme);

        DrawVerticalDivider(canvas, overlay.ZoomInRect.Right + 6.0f, zoomBarRect.Top + 9.0f, zoomBarRect.Bottom - 9.0f, in theme);

        DrawActionButton(canvas, overlay.ZoomFitRect, ActionIcon.Fit, isEnabled: true, isActive: false, isDanger: false, overlay.IsHovered(overlay.ZoomFitRect), overlay.IsPressed(overlay.ZoomFitRect), in theme);
    }

    private void DrawThemePopover(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect themePopoverRect = overlay.ThemePopoverRect;
        float alpha = overlay.ThemePopoverAlpha;
        ReadOnlySpan<BackgroundStyle> styles = OverlayHandler.Styles;
        ReadOnlySpan<SKRect> cardRects = overlay.BackgroundCardRects;

        canvas.Save();
        canvas.Translate(0.0f, -(1.0f - alpha) * 4.0f);

        DrawCapsule(canvas, themePopoverRect, 13.0f, in theme, elevated: true, alpha);

        float headerMidY = themePopoverRect.Top + 18.0f;
        textPaint.Color = ModulateAlpha(theme.TextSecondary, alpha);
        canvas.DrawText("Canvas Theme", themePopoverRect.Left + 12.0f, headerMidY + labelTextOffsetY, SKTextAlign.Left, labelFont, textPaint);

        textPaint.Color = ModulateAlpha(theme.TextSecondary, 0.7f * alpha);
        canvas.DrawText("B", themePopoverRect.Right - 12.0f, headerMidY + smallTextOffsetY, SKTextAlign.Right, smallFont, textPaint);

        for (int i = 0; i < styles.Length; i++)
        {
            BackgroundStyle style = styles[i];
            SKRect card = cardRects[i];
            bool isSelected = workspace.Document.Background == style;
            bool isHover = overlay.IsHovered(card);

            (SKColor surface, SKColor minorLine, _, SKColor accentLine, _) = ThemeHelper.GetBackgroundColors(style);

            SKRect previewRect = new(card.Left + 4.0f, card.Top + 4.0f, card.Right - 4.0f, card.Bottom - 20.0f);

            if (isSelected)
            {
                fillPaint.Color = ModulateAlpha(theme.ActivePillSubtle, alpha);
                canvas.DrawRoundRect(card, 9.0f, 9.0f, fillPaint);
            }
            else if (isHover)
            {
                fillPaint.Color = ModulateAlpha(theme.Hover, alpha);
                canvas.DrawRoundRect(card, 9.0f, 9.0f, fillPaint);
            }

            fillPaint.Color = ModulateAlpha(surface, alpha);
            canvas.DrawRoundRect(previewRect, 6.0f, 6.0f, fillPaint);

            DrawMiniPaperPreview(canvas, previewRect, style, ModulateAlpha(minorLine, alpha), ModulateAlpha(accentLine, alpha));

            strokePaint.Color = ModulateAlpha(isSelected ? theme.ActivePill : theme.Border, alpha);
            strokePaint.StrokeWidth = isSelected ? 1.8f : 1.0f;
            canvas.DrawRoundRect(previewRect, 6.0f, 6.0f, strokePaint);

            if (isSelected)
            {
                float badgeX = previewRect.Right - 9.5f;
                float badgeY = previewRect.Top + 9.5f;

                fillPaint.Color = ModulateAlpha(theme.ActivePill, alpha);
                canvas.DrawCircle(badgeX, badgeY, 6.5f, fillPaint);

                strokePaint.Color = ModulateAlpha(theme.OnActivePill, alpha);
                strokePaint.StrokeWidth = 1.45f;
                strokePaint.StrokeCap = SKStrokeCap.Round;
                strokePaint.StrokeJoin = SKStrokeJoin.Round;
                canvas.DrawLine(badgeX - 2.6f, badgeY + 0.1f, badgeX - 0.7f, badgeY + 2.1f, strokePaint);
                canvas.DrawLine(badgeX - 0.7f, badgeY + 2.1f, badgeX + 2.8f, badgeY - 2.0f, strokePaint);
            }

            textPaint.Color = ModulateAlpha(isSelected ? theme.Accent : theme.TextSecondary, alpha);
            canvas.DrawText(ThemeHelper.GetBackgroundName(style), card.MidX, card.Bottom - 10.0f + smallTextOffsetY, SKTextAlign.Center, smallFont, textPaint);
        }

        canvas.Restore();
    }

    private void DrawMiniPaperPreview(SKCanvas canvas, SKRect preview, BackgroundStyle style, SKColor minorLine, SKColor accentLine)
    {
        canvas.Save();
        canvas.ClipRect(SKRect.Inflate(preview, -1.0f, -1.0f));

        if (style is BackgroundStyle.DarkDots)
        {
            fillPaint.Color = minorLine;

            for (float y = preview.Top + 7.0f; y < preview.Bottom - 3.0f; y += 9.0f)
            {
                for (float x = preview.Left + 8.0f; x < preview.Right - 4.0f; x += 11.0f)
                {
                    canvas.DrawCircle(x, y, 1.15f, fillPaint);
                }
            }
        }
        else if (style is BackgroundStyle.WarmPaper)
        {
            strokePaint.Color = minorLine;
            strokePaint.StrokeWidth = 1.0f;

            for (float y = preview.Top + 8.0f; y < preview.Bottom - 2.0f; y += 7.5f)
            {
                canvas.DrawLine(preview.Left, y, preview.Right, y, strokePaint);
            }

            strokePaint.Color = accentLine;
            canvas.DrawLine(preview.Left + 18.0f, preview.Top, preview.Left + 18.0f, preview.Bottom, strokePaint);
        }
        else if (style is not BackgroundStyle.BlankDark)
        {
            strokePaint.Color = minorLine;
            strokePaint.StrokeWidth = 1.0f;

            for (float x = preview.Left + 12.0f; x < preview.Right - 2.0f; x += 12.0f)
            {
                canvas.DrawLine(x, preview.Top, x, preview.Bottom, strokePaint);
            }

            for (float y = preview.Top + 10.0f; y < preview.Bottom - 2.0f; y += 10.0f)
            {
                canvas.DrawLine(preview.Left, y, preview.Right, y, strokePaint);
            }
        }

        canvas.Restore();
    }

    private void DrawActionButton(SKCanvas canvas,
                                  SKRect rect,
                                  ActionIcon icon,
                                  bool isEnabled,
                                  bool isActive,
                                  bool isDanger,
                                  bool isHover,
                                  bool isPressed,
                                  in CanvasTheme theme,
                                  float alphaFactor = 1.0f)
    {
        bool showHover = isEnabled && isHover;
        SKRect buttonRect = isEnabled && isPressed ? SKRect.Inflate(rect, -0.8f, -0.8f) : rect;
        float cornerRadius = MathF.Min(8.0f, buttonRect.Height * 0.28f);

        if (isActive)
        {
            fillPaint.Color = ModulateAlpha(theme.ActivePill, alphaFactor);
            canvas.DrawRoundRect(buttonRect, cornerRadius, cornerRadius, fillPaint);
        }
        else if (showHover)
        {
            SKColor hoverFill;
            if (isDanger)
            {
                hoverFill = theme.Danger.WithAlpha(isPressed ? (byte)52 : (byte)36);
            }
            else
            {
                hoverFill = theme.Hover.WithAlpha(isPressed ? (byte)Math.Min(255, theme.Hover.Alpha * 2) : theme.Hover.Alpha);
            }

            fillPaint.Color = ModulateAlpha(hoverFill, alphaFactor);
            canvas.DrawRoundRect(buttonRect, cornerRadius, cornerRadius, fillPaint);
        }

        SKColor iconColor;
        if (!isEnabled)
        {
            iconColor = theme.TextDisabled;
        }
        else if (isActive)
        {
            iconColor = theme.OnActivePill;
        }
        else if (isDanger && showHover)
        {
            iconColor = theme.Danger;
        }
        else
        {
            iconColor = theme.TextPrimary;
        }

        float iconHalf = MathF.Min(buttonRect.Width, buttonRect.Height) * 0.29f;
        SKRect iconBounds = new(buttonRect.MidX - iconHalf, buttonRect.MidY - iconHalf, buttonRect.MidX + iconHalf, buttonRect.MidY + iconHalf);

        IconHelper.DrawActionIcon(canvas, icon, iconBounds, ModulateAlpha(iconColor, alphaFactor), strokePaint, fillPaint, iconBuilder);
    }

    private void DrawSmallTextButton(SKCanvas canvas, SKRect rect, string text, bool isHover, bool isPressed, in CanvasTheme theme)
    {
        SKRect buttonRect = isPressed ? SKRect.Inflate(rect, -0.8f, -0.8f) : rect;

        if (isHover)
        {
            fillPaint.Color = isPressed ? theme.Hover.WithAlpha((byte)Math.Min(255, theme.Hover.Alpha * 2)) : theme.Hover;
            canvas.DrawRoundRect(buttonRect, 7.0f, 7.0f, fillPaint);
        }

        textPaint.Color = theme.TextPrimary;
        canvas.DrawText(text, buttonRect.MidX, buttonRect.MidY + labelTextOffsetY, SKTextAlign.Center, labelFont, textPaint);
    }

    private void DrawVerticalDivider(SKCanvas canvas, float centerX, float top, float bottom, in CanvasTheme theme, float alphaFactor = 1.0f)
    {
        fillPaint.Color = ModulateAlpha(theme.Divider, alphaFactor);
        canvas.DrawRect(centerX - 0.5f, top, 1.0f, bottom - top, fillPaint);
    }

    private void DrawTooltip(SKCanvas canvas, string text, SKRect anchor, in CanvasTheme theme)
    {
        const float PillHeight = 25.0f;
        float textWidth = smallFont.MeasureText(text);
        float pillWidth = textWidth + 18.0f;

        float left = Math.Clamp(anchor.MidX - (pillWidth * 0.5f), OverlayHandler.Margin, MathF.Max(OverlayHandler.Margin, App.LogicalWidth - OverlayHandler.Margin - pillWidth));
        float top = anchor.Top > App.LogicalHeight * 0.5f ? anchor.Top - PillHeight - 10.0f : anchor.Bottom + 10.0f;
        SKRect pill = new(left, top, left + pillWidth, top + PillHeight);

        DrawCapsule(canvas, pill, 7.0f, in theme, elevated: true);

        textPaint.Color = theme.TextPrimary;
        canvas.DrawText(text, pill.MidX, pill.MidY + smallTextOffsetY, SKTextAlign.Center, smallFont, textPaint);
    }

    private void DrawToast(SKCanvas canvas, string message, float alphaFactor, in CanvasTheme theme)
    {
        const float PillHeight = 34.0f;
        float top = OverlayHandler.Margin - ((1.0f - alphaFactor) * 5.0f);
        float width = 28.0f + labelFont.MeasureText(message) + 16.0f;
        float left = (App.LogicalWidth - width) * 0.5f;
        SKRect rect = new(left, top, left + width, top + PillHeight);

        DrawCapsule(canvas, rect, 17.0f, in theme, elevated: true, alphaFactor);

        fillPaint.Color = ModulateAlpha(theme.Accent, alphaFactor);
        canvas.DrawCircle(rect.Left + 15.0f, rect.MidY, 3.0f, fillPaint);

        textPaint.Color = ModulateAlpha(theme.TextPrimary, alphaFactor);
        canvas.DrawText(message, rect.Left + 26.0f, rect.MidY + labelTextOffsetY, SKTextAlign.Left, labelFont, textPaint);
    }

    private static SKColor ModulateAlpha(SKColor color, float factor)
    {
        return factor >= 0.999f ? color : color.WithAlpha((byte)Math.Clamp(MathF.Round(color.Alpha * factor), 0.0f, 255.0f));
    }
}
