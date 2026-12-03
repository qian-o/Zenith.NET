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
    private readonly SKPaint strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly SKPaint textPaint = new() { IsAntialias = true };
    private readonly SKPathBuilder iconBuilder = new();
    private readonly SKFont labelFont;
    private readonly SKFont smallFont;

    private int cachedFps = -1;
    private string fpsText = string.Empty;
    private int cachedZoomPercent = -1;
    private string zoomText = string.Empty;

    public OverlayPass()
    {
        string family;

        if (OperatingSystem.IsMacOS())
        {
            family = "SF Pro Text";
        }
        else if (OperatingSystem.IsWindows())
        {
            family = "Segoe UI";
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

        TelemetryStatsWidth = labelFont.MeasureText($"{App.Context.GraphicsApi} · 999 FPS");
    }

    public float TelemetryStatsWidth { get; }

    public void Draw(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, double framesPerSecond, in CanvasTheme theme)
    {
        DrawTelemetryPill(canvas, workspace, overlay, framesPerSecond, in theme);
        DrawQuickActions(canvas, workspace, overlay, in theme);
        DrawPrimaryDock(canvas, workspace, overlay, in theme);

        if (!overlay.StyleBarRect.IsEmpty && overlay.StyleBarAlpha > 0.02f)
        {
            DrawStyleBar(canvas, workspace, overlay, in theme);
        }

        DrawZoomBar(canvas, workspace, overlay, in theme);

        if (overlay.IsThemePopoverOpen)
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
        iconBuilder?.Dispose();
        textPaint?.Dispose();
        strokePaint?.Dispose();
        fillPaint?.Dispose();
    }

    private void DrawCapsule(SKCanvas canvas, SKRect rect, float radius, in CanvasTheme theme, bool elevated = false, float alphaFactor = 1.0f)
    {
        // Multi-ring translucent geometry replaces SKImageFilter drop shadows to keep rendering single-pass on D3D12.
        float shadowScale = (elevated ? 1.18f : 1.0f) * alphaFactor;

        fillPaint.Color = ModulateAlpha(theme.Shadow, 0.16f * shadowScale);
        canvas.DrawRoundRect(new SKRect(rect.Left - 3.0f, rect.Top + 1.0f, rect.Right + 3.0f, rect.Bottom + 7.5f), radius + 3.0f, radius + 3.0f, fillPaint);

        fillPaint.Color = ModulateAlpha(theme.Shadow, 0.28f * shadowScale);
        canvas.DrawRoundRect(new SKRect(rect.Left - 1.5f, rect.Top + 1.5f, rect.Right + 1.5f, rect.Bottom + 5.0f), radius + 1.5f, radius + 1.5f, fillPaint);

        fillPaint.Color = ModulateAlpha(theme.Shadow, 0.42f * shadowScale);
        canvas.DrawRoundRect(new SKRect(rect.Left - 0.5f, rect.Top + 1.0f, rect.Right + 0.5f, rect.Bottom + 2.5f), radius + 0.5f, radius + 0.5f, fillPaint);

        fillPaint.Color = ModulateAlpha(elevated ? theme.Elevated : theme.Surface, alphaFactor);
        canvas.DrawRoundRect(rect, radius, radius, fillPaint);

        strokePaint.Color = ModulateAlpha(theme.Border, alphaFactor);
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(rect, radius, radius, strokePaint);
    }

    private void DrawTelemetryPill(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, double framesPerSecond, in CanvasTheme theme)
    {
        SKRect telemetryRect = overlay.TelemetryRect;
        SKRect msaaChipRect = overlay.MsaaChipRect;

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
        canvas.DrawText(fpsText, telemetryRect.Left + 24.0f, telemetryRect.MidY + 4.0f, SKTextAlign.Left, labelFont, textPaint);

        bool msaaEnabled = workspace.IsMsaaEnabled;
        bool msaaHover = overlay.IsHovered(msaaChipRect);

        if (msaaEnabled)
        {
            fillPaint.Color = theme.ActivePillSubtle;
            canvas.DrawRoundRect(msaaChipRect, 6.0f, 6.0f, fillPaint);
        }
        else if (msaaHover)
        {
            fillPaint.Color = theme.Hover;
            canvas.DrawRoundRect(msaaChipRect, 6.0f, 6.0f, fillPaint);
        }

        strokePaint.Color = msaaEnabled ? theme.Accent.WithAlpha(110) : theme.Border;
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(msaaChipRect, 6.0f, 6.0f, strokePaint);

        textPaint.Color = msaaEnabled ? theme.Accent : theme.TextSecondary;
        canvas.DrawText(msaaEnabled ? "MSAA 4x" : "MSAA", msaaChipRect.MidX, msaaChipRect.MidY + 3.5f, SKTextAlign.Center, smallFont, textPaint);
    }

    private void DrawQuickActions(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect quickActionsRect = overlay.QuickActionsRect;

        DrawCapsule(canvas, quickActionsRect, 12.0f, in theme);

        DrawActionButton(canvas, overlay.UndoRect, ActionIcon.Undo, workspace.Document.CanUndo, isActive: false, isDanger: false, overlay.IsHovered(overlay.UndoRect), in theme);
        DrawActionButton(canvas, overlay.RedoRect, ActionIcon.Redo, workspace.Document.CanRedo, isActive: false, isDanger: false, overlay.IsHovered(overlay.RedoRect), in theme);
        DrawVerticalDivider(canvas, overlay.RedoRect.Right + (OverlayHandler.GroupDividerWidth * 0.5f), quickActionsRect.Top + 11.0f, quickActionsRect.Bottom - 11.0f, in theme);
        DrawActionButton(canvas, overlay.ThemeButtonRect, ActionIcon.Theme, isEnabled: true, isActive: overlay.IsThemePopoverOpen, isDanger: false, overlay.IsHovered(overlay.ThemeButtonRect), in theme);
        DrawActionButton(canvas, overlay.ClearButtonRect, ActionIcon.Clear, workspace.Document.StrokeCount > 0, isActive: false, isDanger: true, overlay.IsHovered(overlay.ClearButtonRect), in theme);
        DrawActionButton(canvas, overlay.ExportButtonRect, ActionIcon.Export, isEnabled: true, isActive: false, isDanger: false, overlay.IsHovered(overlay.ExportButtonRect), in theme);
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

            if (i is 1 or 5)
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

        DrawCapsule(canvas, styleBarRect, 12.0f, in theme, elevated: false, alpha);

        ToolKind tool = workspace.ActiveTool;
        if (tool is ToolKind.Eraser)
        {
            DrawActionButton(canvas, overlay.PartialModeRect, ActionIcon.PartialErase, isEnabled: true, workspace.Brush.EraserMode is EraserMode.Partial, isDanger: false, overlay.IsHovered(overlay.PartialModeRect), in theme, alpha);
            DrawActionButton(canvas, overlay.StrokeModeRect, ActionIcon.StrokeErase, isEnabled: true, workspace.Brush.EraserMode is EraserMode.Stroke, isDanger: false, overlay.IsHovered(overlay.StrokeModeRect), in theme, alpha);
            DrawVerticalDivider(canvas, overlay.StrokeModeRect.Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
            DrawSizePresetDots(canvas, overlay, workspace.Brush.GetSizeIndex(tool), EraserDotRadii, isEraser: true, theme.TextPrimary, in theme, alpha);
        }
        else if (tool is ToolKind.Select)
        {
            DrawSwatches(canvas, overlay, selectedIndex: -1, in theme, alpha);
            DrawVerticalDivider(canvas, overlay.SwatchRects[^1].Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
            DrawActionButton(canvas, overlay.SelectDuplicateRect, ActionIcon.Duplicate, isEnabled: true, isActive: false, isDanger: false, overlay.IsHovered(overlay.SelectDuplicateRect), in theme, alpha);
            DrawActionButton(canvas, overlay.SelectDeleteRect, ActionIcon.Trash, isEnabled: true, isActive: false, isDanger: true, overlay.IsHovered(overlay.SelectDeleteRect), in theme, alpha);
        }
        else
        {
            DrawSwatches(canvas, overlay, workspace.Brush.ColorIndex, in theme, alpha);
            DrawVerticalDivider(canvas, overlay.SwatchRects[^1].Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);

            SKColor currentInk = ThemeHelper.GetInkColor(workspace.Brush.ColorIndex);
            DrawSizePresetDots(canvas, overlay, workspace.Brush.GetSizeIndex(tool), BrushDotRadii, isEraser: false, currentInk, in theme, alpha);

            if (!overlay.ShapeFillRect.IsEmpty)
            {
                DrawVerticalDivider(canvas, overlay.SizePresetRects[^1].Right + (OverlayHandler.GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme, alpha);
                DrawShapeFillButton(canvas, overlay.ShapeFillRect, workspace.Brush.IsShapeFilled, overlay.IsHovered(overlay.ShapeFillRect), in theme, alpha);
            }
        }
    }

    private void DrawSwatches(SKCanvas canvas, OverlayHandler overlay, int selectedIndex, in CanvasTheme theme, float alphaFactor)
    {
        ReadOnlySpan<SKRect> swatchRects = overlay.SwatchRects;

        for (int i = 0; i < swatchRects.Length; i++)
        {
            SKRect rect = swatchRects[i];
            float baseRadius = rect.Width * 0.5f;
            bool isSelected = i == selectedIndex;
            bool isHover = overlay.IsHovered(SKRect.Inflate(rect, 3.0f, 3.0f));
            float radius = isHover ? baseRadius + 1.2f : baseRadius;

            fillPaint.Color = ModulateAlpha(ThemeHelper.InkColors[i], alphaFactor);
            canvas.DrawCircle(rect.MidX, rect.MidY, radius, fillPaint);

            strokePaint.Color = ModulateAlpha(theme.IsLight ? new(15, 23, 42, 42) : new(255, 255, 255, 48), alphaFactor);
            strokePaint.StrokeWidth = 1.0f;
            canvas.DrawCircle(rect.MidX, rect.MidY, radius, strokePaint);

            if (isSelected)
            {
                strokePaint.Color = ModulateAlpha(theme.ActivePill, alphaFactor);
                strokePaint.StrokeWidth = 2.0f;
                canvas.DrawCircle(rect.MidX, rect.MidY, baseRadius + 3.0f, strokePaint);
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

            if (isSelected)
            {
                fillPaint.Color = ModulateAlpha(theme.ActivePillSubtle, alphaFactor);
                canvas.DrawRoundRect(slot, 7.0f, 7.0f, fillPaint);

                strokePaint.Color = ModulateAlpha(theme.Accent.WithAlpha(110), alphaFactor);
                strokePaint.StrokeWidth = 1.0f;
                canvas.DrawRoundRect(slot, 7.0f, 7.0f, strokePaint);
            }
            else if (isHover)
            {
                fillPaint.Color = ModulateAlpha(theme.Hover, alphaFactor);
                canvas.DrawRoundRect(slot, 7.0f, 7.0f, fillPaint);
            }

            if (isEraser)
            {
                strokePaint.Color = ModulateAlpha(isSelected ? theme.Accent : theme.TextSecondary, alphaFactor);
                strokePaint.StrokeWidth = 1.5f;
                canvas.DrawCircle(slot.MidX, slot.MidY, radii[i], strokePaint);
            }
            else
            {
                fillPaint.Color = ModulateAlpha(isSelected ? inkColor : theme.TextSecondary, alphaFactor);
                canvas.DrawCircle(slot.MidX, slot.MidY, radii[i], fillPaint);

                if (isSelected)
                {
                    strokePaint.Color = ModulateAlpha(theme.Border, alphaFactor);
                    strokePaint.StrokeWidth = 1.0f;
                    canvas.DrawCircle(slot.MidX, slot.MidY, radii[i], strokePaint);
                }
            }
        }
    }

    private void DrawShapeFillButton(SKCanvas canvas, SKRect rect, bool isFilled, bool isHover, in CanvasTheme theme, float alphaFactor)
    {
        if (isFilled)
        {
            fillPaint.Color = ModulateAlpha(theme.ActivePillSubtle, alphaFactor);
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, fillPaint);

            strokePaint.Color = ModulateAlpha(theme.Accent.WithAlpha(110), alphaFactor);
            strokePaint.StrokeWidth = 1.0f;
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, strokePaint);
        }
        else if (isHover)
        {
            fillPaint.Color = ModulateAlpha(theme.Hover, alphaFactor);
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, fillPaint);
        }

        SKColor iconColor = ModulateAlpha(isFilled ? theme.Accent : theme.TextPrimary, alphaFactor);
        IconHelper.DrawActionIcon(canvas, ActionIcon.ShapeFill, SKRect.Inflate(rect, -6.0f, -6.0f), iconColor, strokePaint, fillPaint, iconBuilder, isFilled);
    }

    private void DrawZoomBar(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect zoomBarRect = overlay.ZoomBarRect;
        SKRect zoomFitRect = overlay.ZoomFitRect;

        DrawCapsule(canvas, zoomBarRect, 11.0f, in theme);

        int zoomPercent = (int)MathF.Round(workspace.Viewport.Zoom * 100.0f);
        if (zoomPercent != cachedZoomPercent)
        {
            cachedZoomPercent = zoomPercent;
            zoomText = $"{zoomPercent}%";
        }

        DrawSmallTextButton(canvas, overlay.ZoomOutRect, "-", overlay.IsHovered(overlay.ZoomOutRect), in theme);
        DrawSmallTextButton(canvas, overlay.ZoomResetRect, zoomText, overlay.IsHovered(overlay.ZoomResetRect), in theme);
        DrawSmallTextButton(canvas, overlay.ZoomInRect, "+", overlay.IsHovered(overlay.ZoomInRect), in theme);

        DrawVerticalDivider(canvas, overlay.ZoomInRect.Right + 6.0f, zoomBarRect.Top + 9.0f, zoomBarRect.Bottom - 9.0f, in theme);

        if (overlay.IsHovered(zoomFitRect))
        {
            fillPaint.Color = theme.Hover;
            canvas.DrawRoundRect(zoomFitRect, 7.0f, 7.0f, fillPaint);
        }

        IconHelper.DrawActionIcon(canvas, ActionIcon.Fit, SKRect.Inflate(zoomFitRect, -8.5f, -4.5f), theme.TextPrimary, strokePaint, fillPaint, iconBuilder);
    }

    private void DrawThemePopover(SKCanvas canvas, CanvasWorkspace workspace, OverlayHandler overlay, in CanvasTheme theme)
    {
        SKRect themePopoverRect = overlay.ThemePopoverRect;
        ReadOnlySpan<BackgroundStyle> styles = OverlayHandler.Styles;
        ReadOnlySpan<SKRect> cardRects = overlay.BackgroundCardRects;

        DrawCapsule(canvas, themePopoverRect, 13.0f, in theme, elevated: true);

        textPaint.Color = theme.TextSecondary;
        canvas.DrawText("Canvas Theme", themePopoverRect.Left + 12.0f, themePopoverRect.Top + 23.0f, SKTextAlign.Left, labelFont, textPaint);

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
                fillPaint.Color = theme.ActivePillSubtle;
                canvas.DrawRoundRect(card, 9.0f, 9.0f, fillPaint);
            }
            else if (isHover)
            {
                fillPaint.Color = theme.Hover;
                canvas.DrawRoundRect(card, 9.0f, 9.0f, fillPaint);
            }

            fillPaint.Color = surface;
            canvas.DrawRoundRect(previewRect, 6.0f, 6.0f, fillPaint);

            DrawMiniPaperPreview(canvas, previewRect, style, minorLine, accentLine);

            strokePaint.Color = isSelected ? theme.ActivePill : theme.Border;
            strokePaint.StrokeWidth = isSelected ? 1.8f : 1.0f;
            canvas.DrawRoundRect(previewRect, 6.0f, 6.0f, strokePaint);

            textPaint.Color = isSelected ? theme.Accent : theme.TextSecondary;
            canvas.DrawText(ThemeHelper.GetBackgroundName(style), card.MidX, card.Bottom - 6.0f, SKTextAlign.Center, smallFont, textPaint);
        }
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
                                  in CanvasTheme theme,
                                  float alphaFactor = 1.0f)
    {
        bool showHover = isEnabled && isHover;

        if (isActive)
        {
            fillPaint.Color = ModulateAlpha(theme.ActivePill, alphaFactor);
            canvas.DrawRoundRect(rect, 8.0f, 8.0f, fillPaint);
        }
        else if (showHover)
        {
            fillPaint.Color = ModulateAlpha(isDanger ? theme.Danger.WithAlpha(36) : theme.Hover, alphaFactor);
            canvas.DrawRoundRect(rect, 8.0f, 8.0f, fillPaint);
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

        IconHelper.DrawActionIcon(canvas, icon, SKRect.Inflate(rect, -7.5f, -7.5f), ModulateAlpha(iconColor, alphaFactor), strokePaint, fillPaint, iconBuilder);
    }

    private void DrawSmallTextButton(SKCanvas canvas, SKRect rect, string text, bool isHover, in CanvasTheme theme)
    {
        if (isHover)
        {
            fillPaint.Color = theme.Hover;
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, fillPaint);
        }

        textPaint.Color = theme.TextPrimary;
        canvas.DrawText(text, rect.MidX, rect.MidY + 4.0f, SKTextAlign.Center, labelFont, textPaint);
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

        float left = Math.Clamp(anchor.MidX - (pillWidth * 0.5f), OverlayHandler.Margin, App.LogicalWidth - OverlayHandler.Margin - pillWidth);
        float top = anchor.Top > (App.LogicalHeight * 0.5f) ? anchor.Top - PillHeight - 10.0f : anchor.Bottom + 10.0f;
        SKRect pill = new(left, top, left + pillWidth, top + PillHeight);

        DrawCapsule(canvas, pill, 7.0f, in theme, elevated: true);

        textPaint.Color = theme.TextPrimary;
        canvas.DrawText(text, pill.MidX, pill.MidY + 3.5f, SKTextAlign.Center, smallFont, textPaint);
    }

    private void DrawToast(SKCanvas canvas, string message, float alphaFactor, in CanvasTheme theme)
    {
        const float Top = OverlayHandler.Margin + 50.0f;
        byte alpha = (byte)Math.Clamp(MathF.Round(alphaFactor * 255.0f), 0.0f, 255.0f);
        float width = labelFont.MeasureText(message) + 30.0f;
        float left = (App.LogicalWidth - width) * 0.5f;
        SKRect rect = new(left, Top, left + width, Top + 34.0f);

        fillPaint.Color = theme.Elevated.WithAlpha((byte)(theme.Elevated.Alpha * alpha / 255));
        canvas.DrawRoundRect(rect, 17.0f, 17.0f, fillPaint);

        strokePaint.Color = theme.Accent.WithAlpha((byte)(140 * alpha / 255));
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(rect, 17.0f, 17.0f, strokePaint);

        textPaint.Color = theme.TextPrimary.WithAlpha(alpha);
        canvas.DrawText(message, rect.MidX, rect.MidY + 4.0f, SKTextAlign.Center, labelFont, textPaint);
    }

    private static SKColor ModulateAlpha(SKColor color, float factor)
    {
        if (factor >= 0.999f)
        {
            return color;
        }

        return color.WithAlpha((byte)Math.Clamp(MathF.Round(color.Alpha * factor), 0.0f, 255.0f));
    }
}
