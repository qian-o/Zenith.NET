using InkCanvas.Helpers;
using InkCanvas.Models;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Handlers;

internal class OverlayHandler : DisposableObject
{
    private const float Margin = 16.0f;
    private const float DockButtonSize = 34.0f;
    private const float DockButtonGap = 4.0f;
    private const float DockPadding = 6.0f;
    private const float GroupDividerWidth = 13.0f;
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

    private static readonly float[] BrushDotRadii = [2.4f, 4.0f, 5.8f, 7.6f];
    private static readonly float[] EraserDotRadii = [3.0f, 4.6f, 6.2f, 8.0f];

    private readonly SKFont labelFont;
    private readonly SKFont smallFont;
    private readonly SKImageFilter darkDropShadow;
    private readonly SKImageFilter lightDropShadow;
    private readonly float telemetryStatsWidth;
    private readonly SKPaint shadowPaint = new() { IsAntialias = true };
    private readonly SKPaint fadeLayerPaint = new() { IsAntialias = true };
    private readonly SKPaint fillPaint = new() { IsAntialias = true };
    private readonly SKPaint strokePaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly SKPaint textPaint = new() { IsAntialias = true };
    private readonly SKPathBuilder iconBuilder = new();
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
    private int cachedFps = -1;
    private string fpsText = string.Empty;
    private int cachedZoomPercent = -1;
    private string zoomText = string.Empty;
    private string? toastMessage;
    private double toastRemainingSeconds;
    private double toastTotalSeconds;

    public OverlayHandler()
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

        ref readonly CanvasTheme dark = ref ThemeHelper.GetTheme(BackgroundStyle.DarkGrid);
        ref readonly CanvasTheme light = ref ThemeHelper.GetTheme(BackgroundStyle.LightGrid);

        darkDropShadow = SKImageFilter.CreateDropShadow(0.0f, 6.0f, 14.0f, 14.0f, dark.Shadow);
        lightDropShadow = SKImageFilter.CreateDropShadow(0.0f, 5.0f, 12.0f, 12.0f, light.Shadow);
        telemetryStatsWidth = labelFont.MeasureText($"{App.Context.GraphicsApi} · 999 FPS");
    }

    public void ShowToast(string message, double durationSeconds = 2.6)
    {
        toastMessage = message;
        toastRemainingSeconds = durationSeconds;
        toastTotalSeconds = durationSeconds;
    }

    public void Update(WorkspaceHandler workspace, double deltaSeconds)
    {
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

    public bool TryPointerDown(WorkspaceHandler workspace, SKPoint position)
    {
        hoverPosition = position;
        hasHoverPosition = true;
        ComputeLayout(workspace);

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

    public void PointerMove(SKPoint position)
    {
        hoverPosition = position;
        hasHoverPosition = true;
    }

    public void Draw(SKCanvas canvas, WorkspaceHandler workspace)
    {
        ref readonly CanvasTheme theme = ref ThemeHelper.GetTheme(workspace.Document.Background);

        ComputeLayout(workspace);
        UpdateHoveredTooltip(workspace);

        DrawTelemetryPill(canvas, workspace, in theme);
        DrawQuickActions(canvas, workspace, in theme);
        DrawPrimaryDock(canvas, workspace, in theme);

        if (!styleBarRect.IsEmpty && styleBarAlpha > 0.02f)
        {
            DrawStyleBar(canvas, workspace, in theme);
        }

        DrawZoomBar(canvas, workspace, in theme);

        if (isThemePopoverOpen)
        {
            DrawThemePopover(canvas, workspace, in theme);
        }

        if (hoveredTooltipText is not null && hoverDwellSeconds >= TooltipDwellSeconds)
        {
            DrawTooltip(canvas, hoveredTooltipText, hoveredAnchorRect, in theme);
        }

        if (toastMessage is not null && toastRemainingSeconds > 0.0)
        {
            DrawToast(canvas, toastMessage, in theme);
        }

        DrawCanvasCursor(canvas, workspace, in theme);
    }

    protected override void Destroy()
    {
        lightDropShadow?.Dispose();
        darkDropShadow?.Dispose();
        smallFont?.Dispose();
        labelFont?.Dispose();
        iconBuilder?.Dispose();
        textPaint?.Dispose();
        strokePaint?.Dispose();
        fillPaint?.Dispose();
        fadeLayerPaint?.Dispose();
        shadowPaint?.Dispose();
    }

    private void HandleQuickActionsClick(WorkspaceHandler workspace, SKPoint position)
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
            workspace.ExportPng();
        }
    }

    private void HandleStyleBarClick(WorkspaceHandler workspace, SKPoint position)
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

    private void HandleZoomBarClick(WorkspaceHandler workspace, SKPoint position)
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

    private void ComputeLayout(WorkspaceHandler workspace)
    {
        float logicalWidth = App.LogicalWidth;
        float logicalHeight = App.LogicalHeight;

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
            const float capsuleHeight = DockButtonSize + (DockPadding * 2.0f);
            const float totalWidth = (DockPadding * 2.0f) + (5.0f * DockButtonSize) + (3.0f * DockButtonGap) + GroupDividerWidth;
            float left = MathF.Max(telemetryRect.Right + 12.0f, logicalWidth - Margin - totalWidth);

            quickActionsRect = new(left, Margin, left + totalWidth, Margin + capsuleHeight);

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
            const float dockHeight = DockButtonSize + (DockPadding * 2.0f);
            float dockWidth = (DockPadding * 2.0f) + (DockTools.Length * DockButtonSize) + (7.0f * DockButtonGap) + (2.0f * GroupDividerWidth);
            float left = (logicalWidth - dockWidth) * 0.5f;
            float top = logicalHeight - Margin - dockHeight;

            dockRect = new(left, top, left + dockWidth, top + dockHeight);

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

            const float popoverWidth = (Padding * 2.0f) + (CardWidth * 2.0f) + CardGap;
            const float popoverHeight = Padding + HeaderHeight + (CardHeight * 3.0f) + (CardGap * 2.0f) + Padding;
            float left = Math.Clamp(quickActionsRect.Right - popoverWidth, Margin, logicalWidth - Margin - popoverWidth);
            float top = quickActionsRect.Bottom + 8.0f;

            themePopoverRect = new(left, top, left + popoverWidth, top + popoverHeight);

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

    private void ComputeStyleBarLayout(WorkspaceHandler workspace, float logicalWidth)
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
            const float sizeWidth = (BrushSettings.SizePresetCount * SizeSlot) + ((BrushSettings.SizePresetCount - 1) * SizeGap);
            const float barWidth = 10.0f + 64.0f + GroupDividerWidth + sizeWidth + 10.0f;
            float left = (logicalWidth - barWidth) * 0.5f;

            styleBarRect = new(left, top, left + barWidth, top + BarHeight);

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
        const float presetWidth = (BrushSettings.SizePresetCount * SizeSlot) + ((BrushSettings.SizePresetCount - 1) * SizeGap);
        float totalWidth = 12.0f + swatchesWidth + GroupDividerWidth + presetWidth + (hasFillToggle ? GroupDividerWidth + SizeSlot : 0.0f) + 10.0f;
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

    private void UpdateHoveredTooltip(WorkspaceHandler workspace)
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
                    nextText = workspace.Document.IsMsaaEnabled ? "Disable 4x MSAA" : "Enable 4x MSAA";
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

    private void DrawCapsule(SKCanvas canvas, SKRect rect, float radius, in CanvasTheme theme, bool elevated = false)
    {
        shadowPaint.ImageFilter = theme.IsLight ? lightDropShadow : darkDropShadow;
        shadowPaint.Color = elevated ? theme.Elevated : theme.Surface;
        canvas.DrawRoundRect(rect, radius, radius, shadowPaint);

        strokePaint.Color = theme.Border;
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(rect, radius, radius, strokePaint);
    }

    private void DrawTelemetryPill(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        DrawCapsule(canvas, telemetryRect, 11.0f, in theme);

        fillPaint.Color = theme.StatusDot;
        canvas.DrawCircle(telemetryRect.Left + 13.0f, telemetryRect.MidY, 3.2f, fillPaint);

        int fps = (int)Math.Round(workspace.FramesPerSecond);
        if (fps != cachedFps)
        {
            cachedFps = fps;
            fpsText = $"{App.Context.GraphicsApi} · {fps} FPS";
        }

        textPaint.Color = theme.TextSecondary;
        canvas.DrawText(fpsText, telemetryRect.Left + 24.0f, telemetryRect.MidY + 4.0f, SKTextAlign.Left, labelFont, textPaint);

        bool msaaEnabled = workspace.Document.IsMsaaEnabled;
        bool msaaHover = hasHoverPosition && msaaChipRect.Contains(hoverPosition.X, hoverPosition.Y);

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

    private void DrawQuickActions(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        DrawCapsule(canvas, quickActionsRect, 12.0f, in theme);

        DrawActionButton(canvas, undoRect, ActionIcon.Undo, workspace.Document.CanUndo, isActive: false, isDanger: false, in theme);
        DrawActionButton(canvas, redoRect, ActionIcon.Redo, workspace.Document.CanRedo, isActive: false, isDanger: false, in theme);
        DrawVerticalDivider(canvas, redoRect.Right + (GroupDividerWidth * 0.5f), quickActionsRect.Top + 11.0f, quickActionsRect.Bottom - 11.0f, in theme);
        DrawActionButton(canvas, themeButtonRect, ActionIcon.Theme, isEnabled: true, isActive: isThemePopoverOpen, isDanger: false, in theme);
        DrawActionButton(canvas, clearButtonRect, ActionIcon.Clear, workspace.Document.StrokeCount > 0, isActive: false, isDanger: true, in theme);
        DrawActionButton(canvas, exportButtonRect, ActionIcon.Export, isEnabled: true, isActive: false, isDanger: false, in theme);
    }

    private void DrawPrimaryDock(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        DrawCapsule(canvas, dockRect, 14.0f, in theme);

        for (int i = 0; i < DockTools.Length; i++)
        {
            SKRect slot = toolRects[i];
            bool isSelected = workspace.ActiveTool == DockTools[i];

            if (!isSelected && toolHover[i] > 0.01f)
            {
                byte hoverAlpha = (byte)Math.Clamp(MathF.Round(theme.Hover.Alpha * toolHover[i] * 1.4f), 0.0f, 255.0f);
                fillPaint.Color = theme.Hover.WithAlpha(hoverAlpha);
                canvas.DrawRoundRect(slot, 9.0f, 9.0f, fillPaint);
            }

            if (i is 1 or 5)
            {
                DrawVerticalDivider(canvas, slot.Right + (GroupDividerWidth * 0.5f), dockRect.Top + 11.0f, dockRect.Bottom - 11.0f, in theme);
            }
        }

        if (isActivePillInitialized)
        {
            SKRect pillRect = new(activePillX, dockRect.Top + DockPadding, activePillX + DockButtonSize, dockRect.Top + DockPadding + DockButtonSize);
            fillPaint.Color = theme.ActivePill;
            canvas.DrawRoundRect(pillRect, 9.0f, 9.0f, fillPaint);
        }

        for (int i = 0; i < DockTools.Length; i++)
        {
            ToolKind tool = DockTools[i];
            SKRect slot = toolRects[i];
            bool isSelected = workspace.ActiveTool == tool;
            SKColor iconColor = isSelected ? theme.OnActivePill : theme.TextPrimary;
            SKRect iconBounds = SKRect.Inflate(slot, -7.5f, -7.5f);

            IconHelper.DrawToolIcon(canvas, tool, iconBounds, iconColor, strokePaint, fillPaint, iconBuilder);
        }
    }

    private void DrawStyleBar(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        bool useFadeLayer = styleBarAlpha < 0.99f;
        if (useFadeLayer)
        {
            fadeLayerPaint.Color = new(255, 255, 255, (byte)Math.Clamp(MathF.Round(styleBarAlpha * 255.0f), 0.0f, 255.0f));
            canvas.SaveLayer(fadeLayerPaint);
        }

        DrawCapsule(canvas, styleBarRect, 12.0f, in theme);

        ToolKind tool = workspace.ActiveTool;
        if (tool is ToolKind.Eraser)
        {
            DrawActionButton(canvas, partialModeRect, ActionIcon.PartialErase, isEnabled: true, workspace.Brush.EraserMode is EraserMode.Partial, isDanger: false, in theme);
            DrawActionButton(canvas, strokeModeRect, ActionIcon.StrokeErase, isEnabled: true, workspace.Brush.EraserMode is EraserMode.Stroke, isDanger: false, in theme);
            DrawVerticalDivider(canvas, strokeModeRect.Right + (GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme);
            DrawSizePresetDots(canvas, workspace.Brush.GetSizeIndex(tool), EraserDotRadii, isEraser: true, theme.TextPrimary, in theme);
        }
        else if (tool is ToolKind.Select)
        {
            DrawSwatches(canvas, selectedIndex: -1, in theme);
            DrawVerticalDivider(canvas, swatchRects[^1].Right + (GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme);
            DrawActionButton(canvas, selectDuplicateRect, ActionIcon.Duplicate, isEnabled: true, isActive: false, isDanger: false, in theme);
            DrawActionButton(canvas, selectDeleteRect, ActionIcon.Trash, isEnabled: true, isActive: false, isDanger: true, in theme);
        }
        else
        {
            DrawSwatches(canvas, workspace.Brush.ColorIndex, in theme);
            DrawVerticalDivider(canvas, swatchRects[^1].Right + (GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme);

            SKColor currentInk = ThemeHelper.GetInkColor(workspace.Brush.ColorIndex);
            DrawSizePresetDots(canvas, workspace.Brush.GetSizeIndex(tool), BrushDotRadii, isEraser: false, currentInk, in theme);

            if (!shapeFillRect.IsEmpty)
            {
                DrawVerticalDivider(canvas, sizePresetRects[^1].Right + (GroupDividerWidth * 0.5f), styleBarRect.Top + 10.0f, styleBarRect.Bottom - 10.0f, in theme);
                DrawShapeFillButton(canvas, shapeFillRect, workspace.Brush.IsShapeFilled, in theme);
            }
        }

        if (useFadeLayer)
        {
            canvas.Restore();
        }
    }

    private void DrawSwatches(SKCanvas canvas, int selectedIndex, in CanvasTheme theme)
    {
        for (int i = 0; i < swatchRects.Length; i++)
        {
            SKRect rect = swatchRects[i];
            float baseRadius = rect.Width * 0.5f;
            bool isSelected = i == selectedIndex;
            bool isHover = hasHoverPosition && SKRect.Inflate(rect, 3.0f, 3.0f).Contains(hoverPosition.X, hoverPosition.Y);
            float radius = isHover ? baseRadius + 1.2f : baseRadius;

            fillPaint.Color = ThemeHelper.InkColors[i];
            canvas.DrawCircle(rect.MidX, rect.MidY, radius, fillPaint);

            strokePaint.Color = theme.IsLight ? new(15, 23, 42, 42) : new(255, 255, 255, 48);
            strokePaint.StrokeWidth = 1.0f;
            canvas.DrawCircle(rect.MidX, rect.MidY, radius, strokePaint);

            if (isSelected)
            {
                strokePaint.Color = theme.ActivePill;
                strokePaint.StrokeWidth = 2.0f;
                canvas.DrawCircle(rect.MidX, rect.MidY, baseRadius + 3.0f, strokePaint);
            }
        }
    }

    private void DrawSizePresetDots(SKCanvas canvas, int activeIndex, ReadOnlySpan<float> radii, bool isEraser, SKColor inkColor, in CanvasTheme theme)
    {
        for (int i = 0; i < sizePresetRects.Length; i++)
        {
            SKRect slot = sizePresetRects[i];
            bool isSelected = i == activeIndex;
            bool isHover = hasHoverPosition && slot.Contains(hoverPosition.X, hoverPosition.Y);

            if (isSelected)
            {
                fillPaint.Color = theme.ActivePillSubtle;
                canvas.DrawRoundRect(slot, 7.0f, 7.0f, fillPaint);

                strokePaint.Color = theme.Accent.WithAlpha(110);
                strokePaint.StrokeWidth = 1.0f;
                canvas.DrawRoundRect(slot, 7.0f, 7.0f, strokePaint);
            }
            else if (isHover)
            {
                fillPaint.Color = theme.Hover;
                canvas.DrawRoundRect(slot, 7.0f, 7.0f, fillPaint);
            }

            if (isEraser)
            {
                strokePaint.Color = isSelected ? theme.Accent : theme.TextSecondary;
                strokePaint.StrokeWidth = 1.5f;
                canvas.DrawCircle(slot.MidX, slot.MidY, radii[i], strokePaint);
            }
            else
            {
                fillPaint.Color = isSelected ? inkColor : theme.TextSecondary;
                canvas.DrawCircle(slot.MidX, slot.MidY, radii[i], fillPaint);

                if (isSelected)
                {
                    strokePaint.Color = theme.Border;
                    strokePaint.StrokeWidth = 1.0f;
                    canvas.DrawCircle(slot.MidX, slot.MidY, radii[i], strokePaint);
                }
            }
        }
    }

    private void DrawShapeFillButton(SKCanvas canvas, SKRect rect, bool isFilled, in CanvasTheme theme)
    {
        bool isHover = hasHoverPosition && rect.Contains(hoverPosition.X, hoverPosition.Y);

        if (isFilled)
        {
            fillPaint.Color = theme.ActivePillSubtle;
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, fillPaint);

            strokePaint.Color = theme.Accent.WithAlpha(110);
            strokePaint.StrokeWidth = 1.0f;
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, strokePaint);
        }
        else if (isHover)
        {
            fillPaint.Color = theme.Hover;
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, fillPaint);
        }

        SKColor iconColor = isFilled ? theme.Accent : theme.TextPrimary;
        IconHelper.DrawActionIcon(canvas, ActionIcon.ShapeFill, SKRect.Inflate(rect, -6.0f, -6.0f), iconColor, strokePaint, fillPaint, iconBuilder, isFilled);
    }

    private void DrawZoomBar(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        DrawCapsule(canvas, zoomBarRect, 11.0f, in theme);

        int zoomPercent = (int)MathF.Round(workspace.Viewport.Zoom * 100.0f);
        if (zoomPercent != cachedZoomPercent)
        {
            cachedZoomPercent = zoomPercent;
            zoomText = $"{zoomPercent}%";
        }

        DrawSmallTextButton(canvas, zoomOutRect, "-", in theme);
        DrawSmallTextButton(canvas, zoomResetRect, zoomText, in theme);
        DrawSmallTextButton(canvas, zoomInRect, "+", in theme);

        DrawVerticalDivider(canvas, zoomInRect.Right + 6.0f, zoomBarRect.Top + 9.0f, zoomBarRect.Bottom - 9.0f, in theme);

        bool fitHover = hasHoverPosition && zoomFitRect.Contains(hoverPosition.X, hoverPosition.Y);
        if (fitHover)
        {
            fillPaint.Color = theme.Hover;
            canvas.DrawRoundRect(zoomFitRect, 7.0f, 7.0f, fillPaint);
        }

        IconHelper.DrawActionIcon(canvas, ActionIcon.Fit, SKRect.Inflate(zoomFitRect, -8.5f, -4.5f), theme.TextPrimary, strokePaint, fillPaint, iconBuilder);
    }

    private void DrawThemePopover(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        DrawCapsule(canvas, themePopoverRect, 13.0f, in theme, elevated: true);

        textPaint.Color = theme.TextSecondary;
        canvas.DrawText("Canvas Theme", themePopoverRect.Left + 12.0f, themePopoverRect.Top + 23.0f, SKTextAlign.Left, labelFont, textPaint);

        for (int i = 0; i < BackgroundStyles.Length; i++)
        {
            BackgroundStyle style = BackgroundStyles[i];
            SKRect card = backgroundCardRects[i];
            bool isSelected = workspace.Document.Background == style;
            bool isHover = hasHoverPosition && card.Contains(hoverPosition.X, hoverPosition.Y);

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
                                  in CanvasTheme theme)
    {
        bool isHover = isEnabled && hasHoverPosition && rect.Contains(hoverPosition.X, hoverPosition.Y);

        if (isActive)
        {
            fillPaint.Color = theme.ActivePill;
            canvas.DrawRoundRect(rect, 8.0f, 8.0f, fillPaint);
        }
        else if (isHover)
        {
            fillPaint.Color = isDanger ? theme.Danger.WithAlpha(36) : theme.Hover;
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
        else if (isDanger && isHover)
        {
            iconColor = theme.Danger;
        }
        else
        {
            iconColor = theme.TextPrimary;
        }

        IconHelper.DrawActionIcon(canvas, icon, SKRect.Inflate(rect, -7.5f, -7.5f), iconColor, strokePaint, fillPaint, iconBuilder);
    }

    private void DrawSmallTextButton(SKCanvas canvas, SKRect rect, string text, in CanvasTheme theme)
    {
        bool isHover = hasHoverPosition && rect.Contains(hoverPosition.X, hoverPosition.Y);
        if (isHover)
        {
            fillPaint.Color = theme.Hover;
            canvas.DrawRoundRect(rect, 7.0f, 7.0f, fillPaint);
        }

        textPaint.Color = theme.TextPrimary;
        canvas.DrawText(text, rect.MidX, rect.MidY + 4.0f, SKTextAlign.Center, labelFont, textPaint);
    }

    private void DrawVerticalDivider(SKCanvas canvas, float centerX, float top, float bottom, in CanvasTheme theme)
    {
        fillPaint.Color = theme.Divider;
        canvas.DrawRect(centerX - 0.5f, top, 1.0f, bottom - top, fillPaint);
    }

    private void DrawTooltip(SKCanvas canvas, string text, SKRect anchor, in CanvasTheme theme)
    {
        float textWidth = smallFont.MeasureText(text);
        float pillWidth = textWidth + 18.0f;
        const float PillHeight = 25.0f;

        float left = Math.Clamp(anchor.MidX - (pillWidth * 0.5f), Margin, App.LogicalWidth - Margin - pillWidth);
        float top = anchor.Top > (App.LogicalHeight * 0.5f) ? anchor.Top - PillHeight - 10.0f : anchor.Bottom + 10.0f;
        SKRect pill = new(left, top, left + pillWidth, top + PillHeight);

        DrawCapsule(canvas, pill, 7.0f, in theme, elevated: true);

        textPaint.Color = theme.TextPrimary;
        canvas.DrawText(text, pill.MidX, pill.MidY + 3.5f, SKTextAlign.Center, smallFont, textPaint);
    }

    private void DrawToast(SKCanvas canvas, string message, in CanvasTheme theme)
    {
        float alphaFactor = 1.0f;
        if (toastRemainingSeconds < 0.35)
        {
            alphaFactor = (float)(toastRemainingSeconds / 0.35);
        }
        else if (toastTotalSeconds - toastRemainingSeconds < 0.15)
        {
            alphaFactor = (float)((toastTotalSeconds - toastRemainingSeconds) / 0.15);
        }

        byte alpha = (byte)Math.Clamp(MathF.Round(alphaFactor * 255.0f), 0.0f, 255.0f);
        float width = labelFont.MeasureText(message) + 30.0f;
        float left = (App.LogicalWidth - width) * 0.5f;
        const float top = Margin + 50.0f;
        SKRect rect = new(left, top, left + width, top + 34.0f);

        fillPaint.Color = theme.Elevated.WithAlpha((byte)((theme.Elevated.Alpha * alpha) / 255));
        canvas.DrawRoundRect(rect, 17.0f, 17.0f, fillPaint);

        strokePaint.Color = theme.Accent.WithAlpha((byte)((140 * alpha) / 255));
        strokePaint.StrokeWidth = 1.0f;
        canvas.DrawRoundRect(rect, 17.0f, 17.0f, strokePaint);

        textPaint.Color = theme.TextPrimary.WithAlpha(alpha);
        canvas.DrawText(message, rect.MidX, rect.MidY + 4.0f, SKTextAlign.Center, labelFont, textPaint);
    }

    private void DrawCanvasCursor(SKCanvas canvas, WorkspaceHandler workspace, in CanvasTheme theme)
    {
        if (!workspace.HasPointer || IsPointOverUI(workspace.PointerScreen))
        {
            return;
        }

        SKPoint pointer = workspace.PointerScreen;
        float zoom = workspace.Viewport.Zoom;

        if (workspace.IsPanning)
        {
            return;
        }

        if (workspace.IsRightErasing || (!workspace.IsSpaceHeld && workspace.ActiveTool is ToolKind.Eraser))
        {
            float radius = MathF.Max(5.0f, workspace.Brush.EraserRadius * zoom);
            SKColor ringColor = workspace.Brush.EraserMode is EraserMode.Stroke ? theme.Danger : theme.Accent;

            fillPaint.Color = ringColor.WithAlpha(20);
            canvas.DrawCircle(pointer, radius, fillPaint);

            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 160) : new(0, 0, 0, 120);
            strokePaint.StrokeWidth = 2.4f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            strokePaint.Color = ringColor.WithAlpha(220);
            strokePaint.StrokeWidth = 1.35f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            return;
        }

        if (workspace.IsSpaceHeld || workspace.ActiveTool is ToolKind.Hand or ToolKind.Select)
        {
            return;
        }

        if (StrokeBuilder.IsShapeTool(workspace.ActiveTool))
        {
            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 180) : new(0, 0, 0, 120);
            strokePaint.StrokeWidth = 2.4f;
            canvas.DrawLine(pointer.X - 7.5f, pointer.Y, pointer.X + 7.5f, pointer.Y, strokePaint);
            canvas.DrawLine(pointer.X, pointer.Y - 7.5f, pointer.X, pointer.Y + 7.5f, strokePaint);

            strokePaint.Color = theme.Accent;
            strokePaint.StrokeWidth = 1.25f;
            canvas.DrawLine(pointer.X - 7.5f, pointer.Y, pointer.X + 7.5f, pointer.Y, strokePaint);
            canvas.DrawLine(pointer.X, pointer.Y - 7.5f, pointer.X, pointer.Y + 7.5f, strokePaint);

            return;
        }

        if (workspace.ActiveTool is ToolKind.Pen or ToolKind.Marker or ToolKind.Highlighter)
        {
            float radius = MathF.Max(2.5f, workspace.Brush.GetStrokeWidth(workspace.ActiveTool) * 0.5f * zoom);
            SKColor inkColor = ThemeHelper.GetInkColor(workspace.Brush.ColorIndex);

            strokePaint.Color = theme.IsLight ? new(255, 255, 255, 180) : new(0, 0, 0, 130);
            strokePaint.StrokeWidth = 2.2f;
            canvas.DrawCircle(pointer, radius, strokePaint);

            strokePaint.Color = inkColor.WithAlpha(220);
            strokePaint.StrokeWidth = 1.15f;
            canvas.DrawCircle(pointer, radius, strokePaint);
        }
    }

    private static bool ShouldShowStyleBar(WorkspaceHandler workspace)
    {
        if (workspace.ActiveTool is ToolKind.Hand)
        {
            return false;
        }

        if (workspace.ActiveTool is ToolKind.Select)
        {
            return workspace.SelectedIndices.Count > 0 && !workspace.IsTransformingSelection;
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
