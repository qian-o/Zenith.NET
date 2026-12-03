using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;

namespace InkCanvas.Handlers;

internal class OverlayHandler
{
    public const float Margin = 16.0f;
    public const float DockButtonSize = 34.0f;
    public const float DockPadding = 6.0f;
    public const float GroupDividerWidth = 13.0f;

    private const float DockButtonGap = 4.0f;
    private const double TooltipDwellSeconds = 0.20;

    private static readonly ToolKind[] DockTools =
    [
        ToolKind.Select,
        ToolKind.Hand,
        ToolKind.Pen,
        ToolKind.Marker,
        ToolKind.Highlighter,
        ToolKind.Eraser,
        ToolKind.Line,
        ToolKind.Arrow,
        ToolKind.Rectangle,
        ToolKind.Ellipse
    ];

    private static readonly BackgroundStyle[] BackgroundStyles =
    [
        BackgroundStyle.DarkGrid,
        BackgroundStyle.DarkDots,
        BackgroundStyle.Blueprint,
        BackgroundStyle.LightGrid,
        BackgroundStyle.WarmPaper,
        BackgroundStyle.BlankDark
    ];

    private readonly float telemetryStatsWidth;
    private readonly SKRect[] toolRects = new SKRect[DockTools.Length];
    private readonly float[] toolHover = new float[DockTools.Length];
    private readonly SKRect[] swatchRects = new SKRect[ThemeHelper.InkColors.Length];
    private readonly SKRect[] sizePresetRects = new SKRect[BrushSettings.SizePresetCount];
    private readonly SKRect[] backgroundCardRects = new SKRect[BackgroundStyles.Length];

    private SKRect telemetryRect;
    private SKRect msaaChipRect;
    private SKRect quickActionsRect;
    private SKRect undoRect;
    private SKRect redoRect;
    private SKRect themeButtonRect;
    private SKRect clearButtonRect;
    private SKRect exportButtonRect;
    private SKRect dockRect;
    private SKRect styleBarRect;
    private SKRect shapeFillRect;
    private SKRect partialModeRect;
    private SKRect strokeModeRect;
    private SKRect selectDuplicateRect;
    private SKRect selectDeleteRect;
    private SKRect zoomBarRect;
    private SKRect zoomOutRect;
    private SKRect zoomResetRect;
    private SKRect zoomInRect;
    private SKRect zoomFitRect;
    private SKRect themePopoverRect;
    private bool isThemePopoverOpen;
    private float activePillX;
    private bool isActivePillInitialized;
    private float styleBarAlpha;
    private SKPoint hoverPosition;
    private bool hasHoverPosition;
    private int activeTooltipId = -1;
    private string? hoveredTooltipText;
    private SKRect hoveredAnchorRect;
    private double hoverDwellSeconds;
    private string? toastMessage;
    private double toastRemainingSeconds;
    private double toastTotalSeconds;

    public OverlayHandler(float telemetryStatsWidth)
    {
        this.telemetryStatsWidth = telemetryStatsWidth;
    }

    public static ReadOnlySpan<ToolKind> Tools => DockTools;

    public static ReadOnlySpan<BackgroundStyle> Styles => BackgroundStyles;

    public SKRect TelemetryRect => telemetryRect;

    public SKRect MsaaChipRect => msaaChipRect;

    public SKRect QuickActionsRect => quickActionsRect;

    public SKRect UndoRect => undoRect;

    public SKRect RedoRect => redoRect;

    public SKRect ThemeButtonRect => themeButtonRect;

    public SKRect ClearButtonRect => clearButtonRect;

    public SKRect ExportButtonRect => exportButtonRect;

    public SKRect DockRect => dockRect;

    public ReadOnlySpan<SKRect> ToolRects => toolRects;

    public ReadOnlySpan<float> ToolHover => toolHover;

    public SKRect StyleBarRect => styleBarRect;

    public ReadOnlySpan<SKRect> SwatchRects => swatchRects;

    public ReadOnlySpan<SKRect> SizePresetRects => sizePresetRects;

    public SKRect ShapeFillRect => shapeFillRect;

    public SKRect PartialModeRect => partialModeRect;

    public SKRect StrokeModeRect => strokeModeRect;

    public SKRect SelectDuplicateRect => selectDuplicateRect;

    public SKRect SelectDeleteRect => selectDeleteRect;

    public SKRect ZoomBarRect => zoomBarRect;

    public SKRect ZoomOutRect => zoomOutRect;

    public SKRect ZoomResetRect => zoomResetRect;

    public SKRect ZoomInRect => zoomInRect;

    public SKRect ZoomFitRect => zoomFitRect;

    public SKRect ThemePopoverRect => themePopoverRect;

    public ReadOnlySpan<SKRect> BackgroundCardRects => backgroundCardRects;

    public bool IsThemePopoverOpen => isThemePopoverOpen;

    public float ActivePillX => activePillX;

    public bool IsActivePillInitialized => isActivePillInitialized;

    public float StyleBarAlpha => styleBarAlpha;

    public string? HoveredTooltipText => hoveredTooltipText;

    public SKRect HoveredAnchorRect => hoveredAnchorRect;

    public bool ShowTooltip => hoveredTooltipText is not null && hoverDwellSeconds >= TooltipDwellSeconds;

    public string? ToastMessage => toastMessage;

    public float ToastAlphaFactor
    {
        get
        {
            if (toastMessage is null || toastRemainingSeconds <= 0.0)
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
        toastMessage = message;
        toastRemainingSeconds = durationSeconds;
        toastTotalSeconds = durationSeconds;
    }

    public void ExportCanvas(CanvasWorkspace workspace)
    {
        string fileName = ExportHelper.ExportPng(workspace.Document, workspace.Viewport);
        ShowToast($"Saved Exports/{fileName}", 2.6);
    }

    public void Update(CanvasWorkspace workspace, float logicalWidth, float logicalHeight, double deltaSeconds)
    {
        ComputeLayout(workspace, logicalWidth, logicalHeight);
        UpdateHoveredTooltip(workspace);

        float dt = (float)Math.Clamp(deltaSeconds, 0.0, 0.1);
        float hoverBlend = 1.0f - MathF.Exp(-18.0f * dt);
        float pillBlend = 1.0f - MathF.Exp(-22.0f * dt);

        for (int i = 0; i < toolRects.Length; i++)
        {
            float target = (hasHoverPosition && toolRects[i].Contains(hoverPosition.X, hoverPosition.Y)) ? 1.0f : 0.0f;
            toolHover[i] += (target - toolHover[i]) * hoverBlend;
        }

        int activeIndex = FindToolIndex(workspace.ActiveTool);
        if (activeIndex >= 0 && !toolRects[activeIndex].IsEmpty)
        {
            float targetX = toolRects[activeIndex].Left;

            if (!isActivePillInitialized)
            {
                activePillX = targetX;
                isActivePillInitialized = true;
            }
            else
            {
                activePillX += (targetX - activePillX) * pillBlend;
            }
        }

        float targetAlpha = ShouldShowStyleBar(workspace) ? 1.0f : 0.0f;
        styleBarAlpha += (targetAlpha - styleBarAlpha) * (1.0f - MathF.Exp(-20.0f * dt));

        if (activeTooltipId >= 0)
        {
            hoverDwellSeconds += deltaSeconds;
        }

        if (toastRemainingSeconds > 0.0)
        {
            toastRemainingSeconds = Math.Max(0.0, toastRemainingSeconds - deltaSeconds);

            if (toastRemainingSeconds <= 0.0)
            {
                toastMessage = null;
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
        return hasHoverPosition && rect.Contains(hoverPosition.X, hoverPosition.Y);
    }

    public bool IsPointOverUI(SKPoint position)
    {
        if (telemetryRect.Contains(position.X, position.Y)
            || quickActionsRect.Contains(position.X, position.Y)
            || dockRect.Contains(position.X, position.Y)
            || (!styleBarRect.IsEmpty && styleBarRect.Contains(position.X, position.Y))
            || zoomBarRect.Contains(position.X, position.Y))
        {
            return true;
        }

        return isThemePopoverOpen && themePopoverRect.Contains(position.X, position.Y);
    }

    public bool IsPointOverStyleBar(SKPoint position)
    {
        return !styleBarRect.IsEmpty && styleBarRect.Contains(position.X, position.Y);
    }

    public bool IsPointOverInteractiveControl(SKPoint position)
    {
        if (msaaChipRect.Contains(position.X, position.Y)
            || quickActionsRect.Contains(position.X, position.Y)
            || dockRect.Contains(position.X, position.Y)
            || (!styleBarRect.IsEmpty && styleBarRect.Contains(position.X, position.Y))
            || zoomBarRect.Contains(position.X, position.Y))
        {
            return true;
        }

        return isThemePopoverOpen && themePopoverRect.Contains(position.X, position.Y);
    }

    public bool TryPointerDown(CanvasWorkspace workspace, SKPoint position, float logicalWidth, float logicalHeight)
    {
        hoverPosition = position;
        hasHoverPosition = true;
        ComputeLayout(workspace, logicalWidth, logicalHeight);

        if (isThemePopoverOpen)
        {
            if (themePopoverRect.Contains(position.X, position.Y))
            {
                for (int i = 0; i < backgroundCardRects.Length; i++)
                {
                    if (backgroundCardRects[i].Contains(position.X, position.Y))
                    {
                        workspace.SetBackground(BackgroundStyles[i]);
                        isThemePopoverOpen = false;

                        return true;
                    }
                }

                return true;
            }

            if (!themeButtonRect.Contains(position.X, position.Y))
            {
                isThemePopoverOpen = false;

                if (!IsPointOverUI(position))
                {
                    return true;
                }
            }
        }

        if (msaaChipRect.Contains(position.X, position.Y))
        {
            workspace.ToggleMsaa();

            return true;
        }

        if (telemetryRect.Contains(position.X, position.Y))
        {
            return true;
        }

        if (quickActionsRect.Contains(position.X, position.Y))
        {
            HandleQuickActionsClick(workspace, position);

            return true;
        }

        if (dockRect.Contains(position.X, position.Y))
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

        if (!styleBarRect.IsEmpty && styleBarRect.Contains(position.X, position.Y))
        {
            HandleStyleBarClick(workspace, position);

            return true;
        }

        if (zoomBarRect.Contains(position.X, position.Y))
        {
            HandleZoomBarClick(workspace, position);

            return true;
        }

        return false;
    }

    private void HandleQuickActionsClick(CanvasWorkspace workspace, SKPoint position)
    {
        if (undoRect.Contains(position.X, position.Y))
        {
            workspace.Undo();
        }
        else if (redoRect.Contains(position.X, position.Y))
        {
            workspace.Redo();
        }
        else if (themeButtonRect.Contains(position.X, position.Y))
        {
            isThemePopoverOpen = !isThemePopoverOpen;
        }
        else if (clearButtonRect.Contains(position.X, position.Y))
        {
            workspace.ClearCanvas();
        }
        else if (exportButtonRect.Contains(position.X, position.Y))
        {
            ExportCanvas(workspace);
        }
    }

    private void HandleStyleBarClick(CanvasWorkspace workspace, SKPoint position)
    {
        ToolKind tool = workspace.ActiveTool;

        if (tool is ToolKind.Eraser)
        {
            if (partialModeRect.Contains(position.X, position.Y))
            {
                workspace.SetEraserMode(EraserMode.Partial);

                return;
            }

            if (strokeModeRect.Contains(position.X, position.Y))
            {
                workspace.SetEraserMode(EraserMode.Stroke);

                return;
            }

            for (int i = 0; i < sizePresetRects.Length; i++)
            {
                if (sizePresetRects[i].Contains(position.X, position.Y))
                {
                    workspace.SelectSizeIndex(i);

                    return;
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

        if (tool is ToolKind.Select)
        {
            if (selectDuplicateRect.Contains(position.X, position.Y))
            {
                workspace.DuplicateSelection();
            }
            else if (selectDeleteRect.Contains(position.X, position.Y))
            {
                workspace.DeleteSelection();
            }

            return;
        }

        for (int i = 0; i < sizePresetRects.Length; i++)
        {
            if (sizePresetRects[i].Contains(position.X, position.Y))
            {
                workspace.SelectSizeIndex(i);

                return;
            }
        }

        if (!shapeFillRect.IsEmpty && shapeFillRect.Contains(position.X, position.Y))
        {
            workspace.ToggleShapeFilled();
        }
    }

    private void HandleZoomBarClick(CanvasWorkspace workspace, SKPoint position)
    {
        if (zoomOutRect.Contains(position.X, position.Y))
        {
            workspace.StepZoom(1.0f / 1.25f);
        }
        else if (zoomResetRect.Contains(position.X, position.Y))
        {
            workspace.ResetViewport();
        }
        else if (zoomInRect.Contains(position.X, position.Y))
        {
            workspace.StepZoom(1.25f);
        }
        else if (zoomFitRect.Contains(position.X, position.Y))
        {
            workspace.FitViewport();
        }
    }

    private void ComputeLayout(CanvasWorkspace workspace, float logicalWidth, float logicalHeight)
    {
        // Telemetry badge
        {
            const float MsaaChipWidth = 58.0f;
            float totalWidth = 12.0f + 12.0f + telemetryStatsWidth + 10.0f + MsaaChipWidth + 8.0f;

            telemetryRect = new(Margin, Margin, Margin + totalWidth, Margin + 34.0f);
            float msaaLeft = telemetryRect.Left + 24.0f + telemetryStatsWidth + 10.0f;
            msaaChipRect = new(msaaLeft, telemetryRect.Top + 6.0f, msaaLeft + MsaaChipWidth, telemetryRect.Bottom - 6.0f);
        }

        // Quick actions
        {
            const float CapsuleHeight = DockButtonSize + (DockPadding * 2.0f);
            const float TotalWidth = (DockPadding * 2.0f) + (5.0f * DockButtonSize) + (3.0f * DockButtonGap) + GroupDividerWidth;
            float left = MathF.Max(telemetryRect.Right + 12.0f, logicalWidth - Margin - TotalWidth);

            quickActionsRect = new(left, Margin, left + TotalWidth, Margin + CapsuleHeight);

            float x = quickActionsRect.Left + DockPadding;
            float y = quickActionsRect.Top + DockPadding;

            undoRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + DockButtonGap;

            redoRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + GroupDividerWidth;

            themeButtonRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + DockButtonGap;

            clearButtonRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
            x += DockButtonSize + DockButtonGap;

            exportButtonRect = new(x, y, x + DockButtonSize, y + DockButtonSize);
        }

        // Primary dock
        {
            const float DockHeight = DockButtonSize + (DockPadding * 2.0f);
            float dockWidth = (DockPadding * 2.0f) + (DockTools.Length * DockButtonSize) + (7.0f * DockButtonGap) + (2.0f * GroupDividerWidth);
            float left = (logicalWidth - dockWidth) * 0.5f;
            float top = logicalHeight - Margin - DockHeight;

            dockRect = new(left, top, left + dockWidth, top + DockHeight);

            float x = dockRect.Left + DockPadding;
            float y = dockRect.Top + DockPadding;

            for (int i = 0; i < DockTools.Length; i++)
            {
                toolRects[i] = new(x, y, x + DockButtonSize, y + DockButtonSize);
                x += DockButtonSize;

                if (i is 1 or 5)
                {
                    x += GroupDividerWidth;
                }
                else if (i < DockTools.Length - 1)
                {
                    x += DockButtonGap;
                }
            }

            if (!isActivePillInitialized)
            {
                int activeIndex = FindToolIndex(workspace.ActiveTool);
                if (activeIndex >= 0)
                {
                    activePillX = toolRects[activeIndex].Left;
                    isActivePillInitialized = true;
                }
            }
        }

        ComputeStyleBarLayout(workspace, logicalWidth);

        // Zoom pill
        {
            const float ZoomHeight = 36.0f;
            const float SlotHeight = 24.0f;
            const float ZoomWidth = 166.0f;
            float left = MathF.Max(dockRect.Right + 12.0f, logicalWidth - Margin - ZoomWidth);
            float top = logicalHeight - Margin - ZoomHeight;

            zoomBarRect = new(left, top, left + ZoomWidth, top + ZoomHeight);

            float y = zoomBarRect.Top + ((ZoomHeight - SlotHeight) * 0.5f);
            float x = zoomBarRect.Left + 6.0f;

            zoomOutRect = new(x, y, x + 24.0f, y + SlotHeight);
            x += 28.0f;

            zoomResetRect = new(x, y, x + 52.0f, y + SlotHeight);
            x += 56.0f;

            zoomInRect = new(x, y, x + 24.0f, y + SlotHeight);
            x += 36.0f;

            zoomFitRect = new(x, y, x + 34.0f, y + SlotHeight);
        }

        if (isThemePopoverOpen)
        {
            const float HeaderHeight = 24.0f;
            const float CardWidth = 98.0f;
            const float CardHeight = 58.0f;
            const float CardGap = 8.0f;
            const float Padding = 10.0f;
            const float PopoverWidth = (Padding * 2.0f) + (CardWidth * 2.0f) + CardGap;
            const float PopoverHeight = Padding + HeaderHeight + (CardHeight * 3.0f) + (CardGap * 2.0f) + Padding;

            float left = Math.Clamp(quickActionsRect.Right - PopoverWidth, Margin, logicalWidth - Margin - PopoverWidth);
            float top = quickActionsRect.Bottom + 8.0f;

            themePopoverRect = new(left, top, left + PopoverWidth, top + PopoverHeight);

            for (int i = 0; i < BackgroundStyles.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cardLeft = themePopoverRect.Left + Padding + (col * (CardWidth + CardGap));
                float cardTop = themePopoverRect.Top + Padding + HeaderHeight + (row * (CardHeight + CardGap));

                backgroundCardRects[i] = new(cardLeft, cardTop, cardLeft + CardWidth, cardTop + CardHeight);
            }
        }
        else
        {
            themePopoverRect = SKRect.Empty;
        }
    }

    private void ComputeStyleBarLayout(CanvasWorkspace workspace, float logicalWidth)
    {
        const float BarHeight = 40.0f;
        const float SwatchDiameter = 18.0f;
        const float SwatchPitch = 25.0f;
        const float SizeSlot = 28.0f;
        const float SizeGap = 2.0f;

        shapeFillRect = SKRect.Empty;
        partialModeRect = SKRect.Empty;
        strokeModeRect = SKRect.Empty;
        selectDuplicateRect = SKRect.Empty;
        selectDeleteRect = SKRect.Empty;

        if (!ShouldShowStyleBar(workspace))
        {
            styleBarRect = SKRect.Empty;

            return;
        }

        ToolKind tool = workspace.ActiveTool;
        float top = dockRect.Top - 8.0f - BarHeight;

        if (tool is ToolKind.Eraser)
        {
            const float SizeWidth = (BrushSettings.SizePresetCount * SizeSlot) + ((BrushSettings.SizePresetCount - 1) * SizeGap);
            const float BarWidth = 10.0f + 64.0f + GroupDividerWidth + SizeWidth + 10.0f;
            float left = (logicalWidth - BarWidth) * 0.5f;

            styleBarRect = new(left, top, left + BarWidth, top + BarHeight);

            float buttonTop = styleBarRect.MidY - 15.0f;
            float x = styleBarRect.Left + 10.0f;

            partialModeRect = new(x, buttonTop, x + 30.0f, buttonTop + 30.0f);
            strokeModeRect = new(x + 34.0f, buttonTop, x + 64.0f, buttonTop + 30.0f);

            x += 64.0f + GroupDividerWidth;
            float dotTop = styleBarRect.MidY - (SizeSlot * 0.5f);

            for (int i = 0; i < sizePresetRects.Length; i++)
            {
                sizePresetRects[i] = new(x, dotTop, x + SizeSlot, dotTop + SizeSlot);
                x += SizeSlot + SizeGap;
            }

            return;
        }

        float swatchesWidth = (ThemeHelper.InkColors.Length * SwatchPitch) - (SwatchPitch - SwatchDiameter);

        if (tool is ToolKind.Select)
        {
            float barWidth = 12.0f + swatchesWidth + GroupDividerWidth + 64.0f + 10.0f;
            float left = (logicalWidth - barWidth) * 0.5f;

            styleBarRect = new(left, top, left + barWidth, top + BarHeight);

            float x = styleBarRect.Left + 12.0f;
            float swatchTop = styleBarRect.MidY - (SwatchDiameter * 0.5f);

            for (int i = 0; i < swatchRects.Length; i++)
            {
                swatchRects[i] = new(x, swatchTop, x + SwatchDiameter, swatchTop + SwatchDiameter);
                x += SwatchPitch;
            }

            float actionsLeft = swatchRects[^1].Right + GroupDividerWidth;
            float buttonTop = styleBarRect.MidY - 15.0f;

            selectDuplicateRect = new(actionsLeft, buttonTop, actionsLeft + 30.0f, buttonTop + 30.0f);
            selectDeleteRect = new(actionsLeft + 34.0f, buttonTop, actionsLeft + 64.0f, buttonTop + 30.0f);

            return;
        }

        bool hasFillToggle = tool is ToolKind.Rectangle or ToolKind.Ellipse;
        const float PresetWidth = (BrushSettings.SizePresetCount * SizeSlot) + ((BrushSettings.SizePresetCount - 1) * SizeGap);
        float totalWidth = 12.0f + swatchesWidth + GroupDividerWidth + PresetWidth + (hasFillToggle ? GroupDividerWidth + SizeSlot : 0.0f) + 10.0f;
        float barLeft = (logicalWidth - totalWidth) * 0.5f;

        styleBarRect = new(barLeft, top, barLeft + totalWidth, top + BarHeight);

        float cursorX = styleBarRect.Left + 12.0f;
        float swatchY = styleBarRect.MidY - (SwatchDiameter * 0.5f);

        for (int i = 0; i < swatchRects.Length; i++)
        {
            swatchRects[i] = new(cursorX, swatchY, cursorX + SwatchDiameter, swatchY + SwatchDiameter);
            cursorX += SwatchPitch;
        }

        cursorX = swatchRects[^1].Right + GroupDividerWidth;
        float sizeTop = styleBarRect.MidY - (SizeSlot * 0.5f);

        for (int i = 0; i < sizePresetRects.Length; i++)
        {
            sizePresetRects[i] = new(cursorX, sizeTop, cursorX + SizeSlot, sizeTop + SizeSlot);
            cursorX += SizeSlot + SizeGap;
        }

        if (hasFillToggle)
        {
            cursorX += GroupDividerWidth - SizeGap;
            shapeFillRect = new(cursorX, sizeTop, cursorX + SizeSlot, sizeTop + SizeSlot);
        }
    }

    private void UpdateHoveredTooltip(CanvasWorkspace workspace)
    {
        int nextId = -1;
        string? nextText = null;
        SKRect nextAnchor = SKRect.Empty;

        if (hasHoverPosition)
        {
            for (int i = 0; i < toolRects.Length; i++)
            {
                if (toolRects[i].Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = i;
                    nextText = GetToolTooltip(DockTools[i]);
                    nextAnchor = toolRects[i];

                    break;
                }
            }

            if (nextId < 0)
            {
                if (undoRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 100;
                    nextText = "Undo  Ctrl+Z";
                    nextAnchor = undoRect;
                }
                else if (redoRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 101;
                    nextText = "Redo  Ctrl+Y";
                    nextAnchor = redoRect;
                }
                else if (themeButtonRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 102;
                    nextText = "Canvas Theme  B";
                    nextAnchor = themeButtonRect;
                }
                else if (clearButtonRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 103;
                    nextText = "Clear Canvas";
                    nextAnchor = clearButtonRect;
                }
                else if (exportButtonRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 104;
                    nextText = "Export PNG  Ctrl+S";
                    nextAnchor = exportButtonRect;
                }
                else if (msaaChipRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 105;
                    nextText = workspace.IsMsaaEnabled ? "Disable 4x MSAA" : "Enable 4x MSAA";
                    nextAnchor = msaaChipRect;
                }
                else if (zoomResetRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 106;
                    nextText = "Reset View  Ctrl+0";
                    nextAnchor = zoomResetRect;
                }
                else if (zoomFitRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 107;
                    nextText = "Fit Content";
                    nextAnchor = zoomFitRect;
                }
                else if (!partialModeRect.IsEmpty && partialModeRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 108;
                    nextText = "Partial Eraser";
                    nextAnchor = partialModeRect;
                }
                else if (!strokeModeRect.IsEmpty && strokeModeRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 109;
                    nextText = "Whole-Stroke Eraser";
                    nextAnchor = strokeModeRect;
                }
                else if (!shapeFillRect.IsEmpty && shapeFillRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 110;
                    nextText = workspace.Brush.IsShapeFilled ? "Outline Only" : "Fill Shape";
                    nextAnchor = shapeFillRect;
                }
                else if (!selectDuplicateRect.IsEmpty && selectDuplicateRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 111;
                    nextText = "Duplicate  Ctrl+D";
                    nextAnchor = selectDuplicateRect;
                }
                else if (!selectDeleteRect.IsEmpty && selectDeleteRect.Contains(hoverPosition.X, hoverPosition.Y))
                {
                    nextId = 112;
                    nextText = "Delete  Del";
                    nextAnchor = selectDeleteRect;
                }
            }
        }

        if (nextId != activeTooltipId)
        {
            activeTooltipId = nextId;
            hoverDwellSeconds = 0.0;
        }

        hoveredTooltipText = nextText;
        hoveredAnchorRect = nextAnchor;
    }

    private static bool ShouldShowStyleBar(CanvasWorkspace workspace)
    {
        if (workspace.ActiveTool is ToolKind.Hand)
        {
            return false;
        }

        if (workspace.ActiveTool is ToolKind.Select)
        {
            return workspace.Selection.HasSelection && !workspace.Selection.IsTransforming;
        }

        return true;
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
            ToolKind.Select => "Select & Resize  V",

            ToolKind.Hand => "Pan Canvas  H / Space",

            ToolKind.Pen => "Ink Pen  P",

            ToolKind.Marker => "Marker  M",

            ToolKind.Highlighter => "Highlighter  I",

            ToolKind.Eraser => "Eraser  E (Right-Drag)",

            ToolKind.Line => "Line  L (Shift: 45°)",

            ToolKind.Arrow => "Arrow  A (Shift: 45°)",

            ToolKind.Rectangle => "Rectangle  R (Shift: Square)",

            ToolKind.Ellipse => "Ellipse  O (Shift: Circle)",

            _ => string.Empty
        };
    }
}
