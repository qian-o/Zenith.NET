using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Handlers;

internal class OverlayHandler(float telemetryStatsWidth)
{
    public const float Margin = 16.0f;
    public const float DockButtonSize = 34.0f;
    public const float DockPadding = 6.0f;
    public const float GroupDividerWidth = 13.0f;

    private const int DockToolCount = 8;
    private const float DockButtonGap = 4.0f;
    private const float SwatchDiameter = 18.0f;
    private const float SwatchPitch = 25.0f;
    private const float SizeSlot = 28.0f;
    private const float SizeGap = 2.0f;
    private const double TooltipDwellSeconds = 0.20;

    private static readonly ToolKind[] DockTools = [ToolKind.Select, ToolKind.Pen, ToolKind.Highlighter, ToolKind.Eraser, ToolKind.Line, ToolKind.Arrow, ToolKind.Rectangle, ToolKind.Ellipse];
    private static readonly BackgroundStyle[] BackgroundStyles = [BackgroundStyle.DarkGrid, BackgroundStyle.DarkDots, BackgroundStyle.Blueprint, BackgroundStyle.LightGrid, BackgroundStyle.WarmPaper, BackgroundStyle.BlankDark];

    private readonly SKRect[] toolRects = new SKRect[DockTools.Length];
    private readonly float[] toolHover = new float[DockTools.Length];
    private readonly SKRect[] swatchRects = new SKRect[BrushSettings.PaletteCount];
    private readonly SKRect[] sizePresetRects = new SKRect[BrushSettings.SizePresetCount];
    private readonly SKRect[] backgroundCardRects = new SKRect[BackgroundStyles.Length];

    private SKPoint hoverPosition;
    private bool hasHoverPosition;
    private bool isPointerPressed;
    private TooltipTarget activeTooltipTarget;
    private int activeTooltipIndex = -1;
    private double hoverDwellSeconds;
    private double toastRemainingSeconds;
    private double toastTotalSeconds;

    public static ReadOnlySpan<ToolKind> Tools => DockTools;

    public static ReadOnlySpan<BackgroundStyle> Styles => BackgroundStyles;

    public SKRect TelemetryRect { get; private set; }

    public SKRect QuickActionsRect { get; private set; }

    public SKRect UndoRect { get; private set; }

    public SKRect RedoRect { get; private set; }

    public SKRect ThemeButtonRect { get; private set; }

    public SKRect ClearButtonRect { get; private set; }

    public SKRect ExportButtonRect { get; private set; }

    public SKRect DockRect { get; private set; }

    public ReadOnlySpan<SKRect> ToolRects => toolRects;

    public ReadOnlySpan<float> ToolHover => toolHover;

    public SKRect StyleBarRect { get; private set; }

    public ToolKind StyleBarTool { get; private set; } = ToolKind.Pen;

    public bool IsStyleBarVisible { get; private set; }

    public float StyleBarAlpha { get; private set; }

    public ReadOnlySpan<SKRect> SwatchRects => swatchRects;

    public ReadOnlySpan<SKRect> SizePresetRects => sizePresetRects;

    public bool ShowSizePresets { get; private set; }

    public SKRect ShapeFillRect { get; private set; }

    public SKRect PartialModeRect { get; private set; }

    public SKRect StrokeModeRect { get; private set; }

    public SKRect SelectDuplicateRect { get; private set; }

    public SKRect SelectDeleteRect { get; private set; }

    public SKRect ZoomBarRect { get; private set; }

    public SKRect ZoomOutRect { get; private set; }

    public SKRect ZoomResetRect { get; private set; }

    public SKRect ZoomInRect { get; private set; }

    public SKRect ZoomFitRect { get; private set; }

    public SKRect ThemePopoverRect { get; private set; }

    public ReadOnlySpan<SKRect> BackgroundCardRects => backgroundCardRects;

    public bool IsThemePopoverOpen { get; private set; }

    public float ThemePopoverAlpha { get; private set; }

    public float ActivePillX { get; private set; }

    public bool IsActivePillInitialized { get; private set; }

    public string? HoveredTooltipText { get; private set; }

    public SKRect HoveredAnchorRect { get; private set; }

    public bool ShowTooltip => HoveredTooltipText is not null && hoverDwellSeconds >= TooltipDwellSeconds;

    public string? ToastMessage { get; private set; }

    public float ToastAlphaFactor
    {
        get
        {
            if (ToastMessage is null || toastRemainingSeconds <= 0.0)
            {
                return 0.0f;
            }

            if (toastRemainingSeconds < 0.35)
            {
                return (float)(toastRemainingSeconds / 0.35);
            }

            if (toastTotalSeconds - toastRemainingSeconds < 0.15)
            {
                return (float)((toastTotalSeconds - toastRemainingSeconds) / 0.15);
            }

            return 1.0f;
        }
    }

    public void ShowToast(string message, double durationSeconds = 2.6)
    {
        ToastMessage = message;
        toastRemainingSeconds = durationSeconds;
        toastTotalSeconds = durationSeconds;
    }

    public void ClosePopovers()
    {
        IsThemePopoverOpen = false;
    }

    public void SetPointerPressed(bool isPressed)
    {
        isPointerPressed = isPressed;
    }

    public void ClearCanvas(CanvasWorkspace workspace)
    {
        if (workspace.ClearCanvas())
        {
            ShowToast("Canvas cleared · Ctrl+Z to undo", 2.4);
        }
    }

    public void ExportCanvas(CanvasWorkspace workspace)
    {
        string fileName = ExportHelper.ExportPng(workspace.Document, workspace.Viewport);
        ShowToast($"Saved Exports/{fileName}", 2.6);
    }

    public void Update(CanvasWorkspace workspace, float logicalWidth, float logicalHeight, double deltaSeconds)
    {
        float dt = (float)Math.Clamp(deltaSeconds, 0.0, 0.1);
        float hoverBlend = 1.0f - MathF.Exp(-18.0f * dt);
        float pillBlend = 1.0f - MathF.Exp(-22.0f * dt);
        float styleBlend = 1.0f - MathF.Exp(-20.0f * dt);

        IsStyleBarVisible = ShouldShowStyleBar(workspace);

        float nextStyleAlpha = StyleBarAlpha + (((IsStyleBarVisible ? 1.0f : 0.0f) - StyleBarAlpha) * styleBlend);
        StyleBarAlpha = !IsStyleBarVisible && nextStyleAlpha < 0.01f ? 0.0f : nextStyleAlpha;

        float nextPopoverAlpha = ThemePopoverAlpha + (((IsThemePopoverOpen ? 1.0f : 0.0f) - ThemePopoverAlpha) * pillBlend);
        ThemePopoverAlpha = !IsThemePopoverOpen && nextPopoverAlpha < 0.01f ? 0.0f : nextPopoverAlpha;

        ComputeLayout(workspace, logicalWidth, logicalHeight);
        UpdateHoveredTooltip(workspace);

        for (int i = 0; i < toolRects.Length; i++)
        {
            float target = hasHoverPosition && toolRects[i].Contains(hoverPosition.X, hoverPosition.Y) ? 1.0f : 0.0f;
            toolHover[i] += (target - toolHover[i]) * hoverBlend;
        }

        int activeIndex = FindToolIndex(workspace.ActiveTool);
        if (activeIndex >= 0 && !toolRects[activeIndex].IsEmpty)
        {
            float targetX = toolRects[activeIndex].Left;

            if (!IsActivePillInitialized)
            {
                ActivePillX = targetX;
                IsActivePillInitialized = true;
            }
            else
            {
                ActivePillX += (targetX - ActivePillX) * pillBlend;
            }
        }

        if (activeTooltipTarget is not TooltipTarget.None)
        {
            hoverDwellSeconds += deltaSeconds;
        }

        if (toastRemainingSeconds > 0.0)
        {
            toastRemainingSeconds = Math.Max(0.0, toastRemainingSeconds - deltaSeconds);

            if (toastRemainingSeconds <= 0.0)
            {
                ToastMessage = null;
            }
        }
    }

    public void PointerMove(SKPoint position)
    {
        hoverPosition = position;
        hasHoverPosition = true;
    }

    public bool IsHovered(SKRect rect)
    {
        return hasHoverPosition && !rect.IsEmpty && rect.Contains(hoverPosition.X, hoverPosition.Y);
    }

    public bool IsPressed(SKRect rect)
    {
        return isPointerPressed && IsHovered(rect);
    }

    public bool IsPointOverUI(SKPoint position)
    {
        if (TelemetryRect.Contains(position.X, position.Y)
            || QuickActionsRect.Contains(position.X, position.Y)
            || DockRect.Contains(position.X, position.Y)
            || (IsStyleBarVisible && !StyleBarRect.IsEmpty && StyleBarRect.Contains(position.X, position.Y))
            || ZoomBarRect.Contains(position.X, position.Y))
        {
            return true;
        }

        return IsThemePopoverOpen && ThemePopoverRect.Contains(position.X, position.Y);
    }

    public bool IsPointOverInteractiveControl(SKPoint position)
    {
        return QuickActionsRect.Contains(position.X, position.Y) || DockRect.Contains(position.X, position.Y) || (IsStyleBarVisible && !StyleBarRect.IsEmpty && StyleBarRect.Contains(position.X, position.Y)) || ZoomBarRect.Contains(position.X, position.Y) || (IsThemePopoverOpen && ThemePopoverRect.Contains(position.X, position.Y));
    }

    public bool TryPointerDown(CanvasWorkspace workspace, SKPoint position, float logicalWidth, float logicalHeight)
    {
        hoverPosition = position;
        hasHoverPosition = true;
        IsStyleBarVisible = ShouldShowStyleBar(workspace);
        ComputeLayout(workspace, logicalWidth, logicalHeight);

        if (IsThemePopoverOpen)
        {
            if (ThemePopoverRect.Contains(position.X, position.Y))
            {
                for (int i = 0; i < backgroundCardRects.Length; i++)
                {
                    if (backgroundCardRects[i].Contains(position.X, position.Y))
                    {
                        workspace.SetBackground(BackgroundStyles[i]);

                        return true;
                    }
                }

                return true;
            }

            if (!ThemeButtonRect.Contains(position.X, position.Y))
            {
                IsThemePopoverOpen = false;

                if (!IsPointOverUI(position))
                {
                    return true;
                }
            }
        }

        if (TelemetryRect.Contains(position.X, position.Y))
        {
            return true;
        }

        if (QuickActionsRect.Contains(position.X, position.Y))
        {
            HandleQuickActionsClick(workspace, position);

            return true;
        }

        if (DockRect.Contains(position.X, position.Y))
        {
            for (int i = 0; i < toolRects.Length; i++)
            {
                if (toolRects[i].Contains(position.X, position.Y))
                {
                    workspace.SelectTool(DockTools[i]);

                    return true;
                }
            }

            return true;
        }

        if (IsStyleBarVisible && !StyleBarRect.IsEmpty && StyleBarRect.Contains(position.X, position.Y))
        {
            HandleStyleBarClick(workspace, position);

            return true;
        }

        if (ZoomBarRect.Contains(position.X, position.Y))
        {
            HandleZoomBarClick(workspace, position);

            return true;
        }

        return false;
    }

    private void HandleQuickActionsClick(CanvasWorkspace workspace, SKPoint position)
    {
        if (UndoRect.Contains(position.X, position.Y))
        {
            workspace.Undo();
        }
        else if (RedoRect.Contains(position.X, position.Y))
        {
            workspace.Redo();
        }
        else if (ThemeButtonRect.Contains(position.X, position.Y))
        {
            IsThemePopoverOpen = !IsThemePopoverOpen;
        }
        else if (ClearButtonRect.Contains(position.X, position.Y))
        {
            ClearCanvas(workspace);
        }
        else if (ExportButtonRect.Contains(position.X, position.Y))
        {
            ExportCanvas(workspace);
        }
    }

    private void HandleStyleBarClick(CanvasWorkspace workspace, SKPoint position)
    {
        ToolKind tool = workspace.ActiveTool;
        if (tool is ToolKind.Eraser)
        {
            if (PartialModeRect.Contains(position.X, position.Y))
            {
                workspace.SetEraserMode(EraserMode.Partial);

                return;
            }

            if (StrokeModeRect.Contains(position.X, position.Y))
            {
                workspace.SetEraserMode(EraserMode.Stroke);

                return;
            }

            if (ShowSizePresets)
            {
                for (int i = 0; i < sizePresetRects.Length; i++)
                {
                    if (sizePresetRects[i].Contains(position.X, position.Y))
                    {
                        workspace.SelectSizeIndex(i);

                        return;
                    }
                }
            }

            return;
        }

        for (int i = 0; i < swatchRects.Length; i++)
        {
            if (SKRect.Inflate(swatchRects[i], 3.0f, 3.0f).Contains(position.X, position.Y))
            {
                workspace.SelectColor(i);

                return;
            }
        }

        if (ShowSizePresets)
        {
            for (int i = 0; i < sizePresetRects.Length; i++)
            {
                if (sizePresetRects[i].Contains(position.X, position.Y))
                {
                    workspace.SelectSizeIndex(i);

                    return;
                }
            }
        }

        if (!ShapeFillRect.IsEmpty && ShapeFillRect.Contains(position.X, position.Y))
        {
            workspace.ToggleShapeFilled();

            return;
        }

        if (tool is ToolKind.Select)
        {
            if (SelectDuplicateRect.Contains(position.X, position.Y))
            {
                workspace.DuplicateSelection();
            }
            else if (SelectDeleteRect.Contains(position.X, position.Y))
            {
                workspace.DeleteSelection();
            }
        }
    }

    private void HandleZoomBarClick(CanvasWorkspace workspace, SKPoint position)
    {
        if (ZoomOutRect.Contains(position.X, position.Y))
        {
            workspace.StepZoom(1.0f / 1.25f);
        }
        else if (ZoomResetRect.Contains(position.X, position.Y))
        {
            workspace.ResetViewport();
        }
        else if (ZoomInRect.Contains(position.X, position.Y))
        {
            workspace.StepZoom(1.25f);
        }
        else if (ZoomFitRect.Contains(position.X, position.Y))
        {
            workspace.FitViewport();
        }
    }

    private void ComputeLayout(CanvasWorkspace workspace, float logicalWidth, float logicalHeight)
    {
        // Telemetry badge
        {
            float totalWidth = 24.0f + telemetryStatsWidth + 12.0f;
            TelemetryRect = new(Margin, Margin, Margin + totalWidth, Margin + 34.0f);
        }

        // Quick actions
        {
            const float CapsuleHeight = DockButtonSize + (DockPadding * 2.0f);
            const float TotalWidth = (DockPadding * 2.0f) + (5.0f * DockButtonSize) + (3.0f * DockButtonGap) + GroupDividerWidth;
            float left = MathF.Max(TelemetryRect.Right + 12.0f, logicalWidth - Margin - TotalWidth);

            QuickActionsRect = new(left, Margin, left + TotalWidth, Margin + CapsuleHeight);

            float x = QuickActionsRect.Left + DockPadding;
            float y = QuickActionsRect.Top + DockPadding;

            UndoRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + DockButtonGap;

            RedoRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + GroupDividerWidth;

            ThemeButtonRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + DockButtonGap;

            ClearButtonRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + DockButtonGap;

            ExportButtonRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
        }

        // Primary dock
        {
            const float DockHeight = DockButtonSize + (DockPadding * 2.0f);
            const float DockWidth = (DockPadding * 2.0f) + (DockToolCount * DockButtonSize) + (5.0f * DockButtonGap) + (2.0f * GroupDividerWidth);
            float left = (logicalWidth - DockWidth) * 0.5f;
            float top = logicalHeight - Margin - DockHeight;

            DockRect = new(left, top, left + DockWidth, top + DockHeight);

            float x = DockRect.Left + DockPadding;
            float y = DockRect.Top + DockPadding;

            for (int i = 0; i < DockTools.Length; i++)
            {
                toolRects[i] = new(x, y, x + DockButtonSize, y + DockButtonSize);
                x += DockButtonSize;

                if (HasDockDividerAfter(i))
                {
                    x += GroupDividerWidth;
                }
                else if (i < DockTools.Length - 1)
                {
                    x += DockButtonGap;
                }
            }

            if (!IsActivePillInitialized)
            {
                int activeIndex = FindToolIndex(workspace.ActiveTool);
                if (activeIndex >= 0)
                {
                    ActivePillX = toolRects[activeIndex].Left;
                    IsActivePillInitialized = true;
                }
            }
        }

        ComputeStyleBarLayout(workspace, logicalWidth);

        // Zoom pill
        {
            const float ZoomHeight = 36.0f;
            const float SlotHeight = 24.0f;
            const float ZoomWidth = 166.0f;
            float left = MathF.Max(DockRect.Right + 12.0f, logicalWidth - Margin - ZoomWidth);
            float top = logicalHeight - Margin - ZoomHeight;

            ZoomBarRect = new(left, top, left + ZoomWidth, top + ZoomHeight);

            float y = ZoomBarRect.Top + ((ZoomHeight - SlotHeight) * 0.5f);
            float x = ZoomBarRect.Left + 6.0f;

            ZoomOutRect = new(x, y, x + 24.0f, y + SlotHeight);
            x += 28.0f;

            ZoomResetRect = new(x, y, x + 52.0f, y + SlotHeight);
            x += 56.0f;

            ZoomInRect = new(x, y, x + 24.0f, y + SlotHeight);
            x += 36.0f;

            ZoomFitRect = new(x, y, x + 34.0f, y + SlotHeight);
        }

        if (IsThemePopoverOpen || ThemePopoverAlpha > 0.01f)
        {
            const float HeaderHeight = 24.0f;
            const float CardWidth = 98.0f;
            const float CardHeight = 58.0f;
            const float CardGap = 8.0f;
            const float Padding = 10.0f;
            const float PopoverWidth = (Padding * 2.0f) + (CardWidth * 2.0f) + CardGap;
            const float PopoverHeight = Padding + HeaderHeight + (CardHeight * 3.0f) + (CardGap * 2.0f) + Padding;

            float left = Math.Clamp(QuickActionsRect.Right - PopoverWidth, Margin, logicalWidth - Margin - PopoverWidth);
            float top = QuickActionsRect.Bottom + 8.0f;

            ThemePopoverRect = new(left, top, left + PopoverWidth, top + PopoverHeight);

            for (int i = 0; i < BackgroundStyles.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cardLeft = ThemePopoverRect.Left + Padding + (col * (CardWidth + CardGap));
                float cardTop = ThemePopoverRect.Top + Padding + HeaderHeight + (row * (CardHeight + CardGap));

                backgroundCardRects[i] = new(cardLeft, cardTop, cardLeft + CardWidth, cardTop + CardHeight);
            }
        }
        else
        {
            ThemePopoverRect = SKRect.Empty;
        }
    }

    private void ComputeStyleBarLayout(CanvasWorkspace workspace, float logicalWidth)
    {
        const float BarHeight = 40.0f;
        const float PresetWidth = (BrushSettings.SizePresetCount * SizeSlot) + ((BrushSettings.SizePresetCount - 1) * SizeGap);
        const float SwatchesWidth = (BrushSettings.PaletteCount * SwatchPitch) - (SwatchPitch - SwatchDiameter);

        if (!IsStyleBarVisible)
        {
            if (StyleBarAlpha <= 0.01f)
            {
                StyleBarRect = SKRect.Empty;
                ShowSizePresets = false;
                ShapeFillRect = SKRect.Empty;
                PartialModeRect = SKRect.Empty;
                StrokeModeRect = SKRect.Empty;
                SelectDuplicateRect = SKRect.Empty;
                SelectDeleteRect = SKRect.Empty;
            }

            return;
        }

        ShowSizePresets = false;
        ShapeFillRect = SKRect.Empty;
        PartialModeRect = SKRect.Empty;
        StrokeModeRect = SKRect.Empty;
        SelectDuplicateRect = SKRect.Empty;
        SelectDeleteRect = SKRect.Empty;

        ToolKind tool = workspace.ActiveTool;
        StyleBarTool = tool;
        float top = DockRect.Top - 8.0f - BarHeight;

        if (tool is ToolKind.Eraser)
        {
            const float PartialBarWidth = 10.0f + 64.0f + GroupDividerWidth + PresetWidth + 10.0f;
            const float StrokeBarWidth = 10.0f + 64.0f + 10.0f;

            bool isPartial = workspace.Brush.EraserMode is EraserMode.Partial;
            ShowSizePresets = isPartial;

            float barWidth = isPartial ? PartialBarWidth : StrokeBarWidth;
            float left = (logicalWidth - barWidth) * 0.5f;

            StyleBarRect = new(left, top, left + barWidth, top + BarHeight);

            float buttonTop = StyleBarRect.MidY - 15.0f;
            float x = StyleBarRect.Left + 10.0f;

            PartialModeRect = new(x, buttonTop, x + 30.0f, buttonTop + 30.0f);
            StrokeModeRect = new(x + 34.0f, buttonTop, x + 64.0f, buttonTop + 30.0f);

            if (isPartial)
            {
                LayoutSizePresets(x + 64.0f + GroupDividerWidth, StyleBarRect.MidY);
            }

            return;
        }

        if (tool is ToolKind.Select)
        {
            bool showSizes = workspace.Selection.HasResizableSelection(workspace.Document.Strokes);
            bool showFill = workspace.Selection.HasFillableSelection(workspace.Document.Strokes);
            ShowSizePresets = showSizes;

            float barWidth = 12.0f + SwatchesWidth + (showSizes ? GroupDividerWidth + PresetWidth : 0.0f) + (showFill ? GroupDividerWidth + SizeSlot : 0.0f) + GroupDividerWidth + 64.0f + 10.0f;
            float left = (logicalWidth - barWidth) * 0.5f;

            StyleBarRect = new(left, top, left + barWidth, top + BarHeight);

            float x = LayoutSwatches(StyleBarRect.Left + 12.0f, StyleBarRect.MidY);
            float slotTop = StyleBarRect.MidY - (SizeSlot * 0.5f);

            if (showSizes)
            {
                x = LayoutSizePresets(x + GroupDividerWidth, StyleBarRect.MidY);
            }

            if (showFill)
            {
                x += GroupDividerWidth;
                ShapeFillRect = new(x, slotTop, x + SizeSlot, slotTop + SizeSlot);
                x = ShapeFillRect.Right;
            }

            float actionsLeft = x + GroupDividerWidth;
            float buttonTop = StyleBarRect.MidY - 15.0f;

            SelectDuplicateRect = new(actionsLeft, buttonTop, actionsLeft + 30.0f, buttonTop + 30.0f);
            SelectDeleteRect = new(actionsLeft + 34.0f, buttonTop, actionsLeft + 64.0f, buttonTop + 30.0f);

            return;
        }

        ShowSizePresets = true;
        bool hasFillToggle = tool is ToolKind.Rectangle or ToolKind.Ellipse;
        float totalWidth = 12.0f + SwatchesWidth + GroupDividerWidth + PresetWidth + (hasFillToggle ? GroupDividerWidth + SizeSlot : 0.0f) + 10.0f;
        float barLeft = (logicalWidth - totalWidth) * 0.5f;

        StyleBarRect = new(barLeft, top, barLeft + totalWidth, top + BarHeight);

        float cursorX = LayoutSwatches(StyleBarRect.Left + 12.0f, StyleBarRect.MidY);
        cursorX = LayoutSizePresets(cursorX + GroupDividerWidth, StyleBarRect.MidY);

        if (hasFillToggle)
        {
            float slotTop = StyleBarRect.MidY - (SizeSlot * 0.5f);
            cursorX += GroupDividerWidth;
            ShapeFillRect = new(cursorX, slotTop, cursorX + SizeSlot, slotTop + SizeSlot);
        }
    }

    private float LayoutSwatches(float startX, float centerY)
    {
        float x = startX;
        float top = centerY - (SwatchDiameter * 0.5f);

        for (int i = 0; i < swatchRects.Length; i++)
        {
            swatchRects[i] = new(x, top, x + SwatchDiameter, top + SwatchDiameter);
            x += SwatchPitch;
        }

        return swatchRects[^1].Right;
    }

    private float LayoutSizePresets(float startX, float centerY)
    {
        float x = startX;
        float top = centerY - (SizeSlot * 0.5f);

        for (int i = 0; i < sizePresetRects.Length; i++)
        {
            sizePresetRects[i] = new(x, top, x + SizeSlot, top + SizeSlot);
            x += SizeSlot + SizeGap;
        }

        return sizePresetRects[^1].Right;
    }

    private void UpdateHoveredTooltip(CanvasWorkspace workspace)
    {
        TooltipTarget nextTarget = TooltipTarget.None;
        int nextIndex = -1;
        string? nextText = null;
        SKRect nextAnchor = SKRect.Empty;

        if (hasHoverPosition)
        {
            for (int i = 0; i < toolRects.Length; i++)
            {
                if (toolRects[i].Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextTarget = TooltipTarget.DockTool;
                    nextIndex = i;
                    nextText = GetToolTooltip(DockTools[i]);
                    nextAnchor = toolRects[i];

                    break;
                }
            }

            if (nextTarget is TooltipTarget.None)
            {
                MatchControlTooltips(workspace, ref nextTarget, ref nextText, ref nextAnchor);
            }
        }

        if (nextTarget != activeTooltipTarget || nextIndex != activeTooltipIndex)
        {
            activeTooltipTarget = nextTarget;
            activeTooltipIndex = nextIndex;
            hoverDwellSeconds = 0.0;
        }

        HoveredTooltipText = nextText;
        HoveredAnchorRect = nextAnchor;
    }

    private void MatchControlTooltips(CanvasWorkspace workspace, ref TooltipTarget target, ref string? text, ref SKRect anchor)
    {
        if (TryMatchTooltip(UndoRect, TooltipTarget.Undo, "Undo  Ctrl+Z", ref target, ref text, ref anchor)
            || TryMatchTooltip(RedoRect, TooltipTarget.Redo, "Redo  Ctrl+Y", ref target, ref text, ref anchor)
            || TryMatchTooltip(ThemeButtonRect, TooltipTarget.Theme, "Canvas Theme  B", ref target, ref text, ref anchor)
            || TryMatchTooltip(ClearButtonRect, TooltipTarget.Clear, "Clear Canvas", ref target, ref text, ref anchor)
            || TryMatchTooltip(ExportButtonRect, TooltipTarget.Export, "Export PNG  Ctrl+S", ref target, ref text, ref anchor)
            || TryMatchTooltip(ZoomOutRect, TooltipTarget.ZoomOut, "Zoom Out  Ctrl+-", ref target, ref text, ref anchor)
            || TryMatchTooltip(ZoomResetRect, TooltipTarget.ZoomReset, "Reset View  Ctrl+0", ref target, ref text, ref anchor)
            || TryMatchTooltip(ZoomInRect, TooltipTarget.ZoomIn, "Zoom In  Ctrl++", ref target, ref text, ref anchor)
            || TryMatchTooltip(ZoomFitRect, TooltipTarget.ZoomFit, "Fit Content  F", ref target, ref text, ref anchor))
        {
            return;
        }

        if (!IsStyleBarVisible)
        {
            return;
        }

        if (TryMatchTooltip(PartialModeRect, TooltipTarget.PartialErase, "Partial Eraser", ref target, ref text, ref anchor)
            || TryMatchTooltip(StrokeModeRect, TooltipTarget.StrokeErase, "Whole-Stroke Eraser", ref target, ref text, ref anchor)
            || TryMatchTooltip(SelectDuplicateRect, TooltipTarget.SelectDuplicate, "Duplicate  Ctrl+D", ref target, ref text, ref anchor)
            || TryMatchTooltip(SelectDeleteRect, TooltipTarget.SelectDelete, "Delete  Del", ref target, ref text, ref anchor))
        {
            return;
        }

        if (!ShapeFillRect.IsEmpty && ShapeFillRect.Contains(hoverPosition.X, hoverPosition.Y))
        {
            bool isFilled = workspace.ActiveTool is ToolKind.Select ? workspace.Selection.AreAllFillableFilled(workspace.Document.Strokes) : workspace.Brush.IsShapeFilled;
            target = TooltipTarget.ShapeFill;
            text = isFilled ? "Outline Only" : "Fill Shape";
            anchor = ShapeFillRect;
        }
    }

    private bool TryMatchTooltip(SKRect rect, TooltipTarget candidate, string label, ref TooltipTarget target, ref string? text, ref SKRect anchor)
    {
        if (rect.IsEmpty || !rect.Contains(hoverPosition.X, hoverPosition.Y))
        {
            return false;
        }

        target = candidate;
        text = label;
        anchor = rect;

        return true;
    }

    public static bool HasDockDividerAfter(int index)
    {
        return index is 0 or 3;
    }

    private static bool ShouldShowStyleBar(CanvasWorkspace workspace)
    {
        return workspace.ActiveTool is not ToolKind.Select || (workspace.Selection.HasSelection && !workspace.Selection.IsTransforming);
    }

    private static int FindToolIndex(ToolKind tool)
    {
        for (int i = 0; i < DockTools.Length; i++)
        {
            if (DockTools[i] == tool)
            {
                return i;
            }
        }

        return -1;
    }

    private static string GetToolTooltip(ToolKind tool)
    {
        return tool switch
        {
            ToolKind.Select => "Select & Edit  V",

            ToolKind.Pen => "Ink Pen  P",

            ToolKind.Highlighter => "Highlighter  H",

            ToolKind.Eraser => "Eraser  E",

            ToolKind.Line => "Line  L (Shift: 45°)",

            ToolKind.Arrow => "Arrow  A (Shift: 45°)",

            ToolKind.Rectangle => "Rectangle  R (Shift: Square)",

            ToolKind.Ellipse => "Ellipse  O (Shift: Circle)",

            _ => string.Empty
        };
    }

    private enum TooltipTarget
    {
        None,

        DockTool,

        Undo,

        Redo,

        Theme,

        Clear,

        Export,

        ZoomOut,

        ZoomReset,

        ZoomIn,

        ZoomFit,

        PartialErase,

        StrokeErase,

        ShapeFill,

        SelectDuplicate,

        SelectDelete
    }
}
