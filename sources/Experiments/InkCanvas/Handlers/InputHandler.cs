using System.Numerics;
using InkCanvas.Models;
using Silk.NET.Input;
using SkiaSharp;
using Zenith.NET;

namespace InkCanvas.Handlers;

internal class InputHandler : DisposableObject
{
    private readonly CanvasWorkspace workspace;
    private readonly OverlayHandler overlay;
    private readonly IMouse? mouse;
    private readonly IKeyboard? keyboard;
    private readonly HashSet<Key> pressedKeys = [];

    private PointerGesture activeGesture;
    private MouseButton activeButton;
    private StandardCursor appliedCursor = StandardCursor.Default;
    private SKPoint pointerScreen;
    private bool hasPointer;
    private SKPoint panLastScreen;

    public InputHandler(IInputContext input, CanvasWorkspace workspace, OverlayHandler overlay)
    {
        this.workspace = workspace;
        this.overlay = overlay;

        if (input.Mice.Count > 0)
        {
            mouse = input.Mice[0];
            mouse.MouseDown += OnMouseDown;
            mouse.MouseUp += OnMouseUp;
            mouse.MouseMove += OnMouseMove;
            mouse.Scroll += OnMouseScroll;
        }

        if (input.Keyboards.Count > 0)
        {
            keyboard = input.Keyboards[0];
            keyboard.KeyDown += OnKeyDown;
            keyboard.KeyUp += OnKeyUp;
        }
    }

    public SKPoint PointerScreen => pointerScreen;

    public bool HasPointer => hasPointer;

    public bool IsPanning => activeGesture is PointerGesture.Pan;

    public bool IsSpaceHeld => pressedKeys.Contains(Key.Space);

    private bool IsShiftHeld => pressedKeys.Contains(Key.ShiftLeft) || pressedKeys.Contains(Key.ShiftRight);

    private bool IsPrimaryModifierHeld
    {
        get
        {
            bool hasControl = pressedKeys.Contains(Key.ControlLeft) || pressedKeys.Contains(Key.ControlRight);

            if (OperatingSystem.IsMacOS())
            {
                return hasControl || pressedKeys.Contains(Key.SuperLeft) || pressedKeys.Contains(Key.SuperRight);
            }

            return hasControl;
        }
    }

    protected override void Destroy()
    {
        if (keyboard is not null)
        {
            keyboard.KeyUp -= OnKeyUp;
            keyboard.KeyDown -= OnKeyDown;
        }

        if (mouse is not null)
        {
            mouse.Scroll -= OnMouseScroll;
            mouse.MouseMove -= OnMouseMove;
            mouse.MouseUp -= OnMouseUp;
            mouse.MouseDown -= OnMouseDown;
        }
    }

    private void OnMouseDown(IMouse sender, MouseButton button)
    {
        Vector2 position = App.ToLogicalPosition(sender.Position);
        SKPoint screen = new(position.X, position.Y);
        pointerScreen = screen;
        hasPointer = true;

        if (activeGesture is not PointerGesture.None)
        {
            return;
        }

        if (button is MouseButton.Left && overlay.TryPointerDown(workspace, screen, App.LogicalWidth, App.LogicalHeight))
        {
            activeGesture = PointerGesture.UICapture;
            activeButton = button;
            overlay.SetPointerPressed(true);
            SyncCursor(screen);

            return;
        }

        if (overlay.IsThemePopoverOpen)
        {
            overlay.ClosePopovers();
        }

        if (overlay.IsPointOverUI(screen))
        {
            return;
        }

        if (button is MouseButton.Right or MouseButton.Middle || (button is MouseButton.Left && IsSpaceHeld))
        {
            activeGesture = PointerGesture.Pan;
            activeButton = button;
            panLastScreen = screen;
            workspace.Selection.ClearHover();
            SyncCursor(screen);

            return;
        }

        if (button is not MouseButton.Left)
        {
            return;
        }

        SKPoint world = workspace.Viewport.ScreenToWorld(screen);

        if (workspace.ActiveTool is ToolKind.Eraser)
        {
            activeGesture = PointerGesture.Erase;
            activeButton = button;
            workspace.BeginErase(world);
            SyncCursor(screen);

            return;
        }

        if (workspace.ActiveTool is ToolKind.Select)
        {
            activeGesture = PointerGesture.Select;
            activeButton = button;
            workspace.Selection.BeginPointer(workspace.Document, workspace.Viewport, screen, world, IsShiftHeld);
            SyncCursor(screen);

            return;
        }

        if (StrokeBuilder.IsDrawingTool(workspace.ActiveTool))
        {
            activeGesture = PointerGesture.Draw;
            activeButton = button;
            workspace.BeginStroke(world);
        }
    }

    private void OnMouseMove(IMouse sender, Vector2 position)
    {
        position = App.ToLogicalPosition(position);

        SKPoint screen = new(position.X, position.Y);
        pointerScreen = screen;
        hasPointer = true;

        overlay.PointerMove(screen);

        switch (activeGesture)
        {
            case PointerGesture.UICapture:
                SyncCursor(screen);
                break;

            case PointerGesture.Pan:
                workspace.Viewport.PanBy(new(screen.X - panLastScreen.X, screen.Y - panLastScreen.Y));
                panLastScreen = screen;
                SyncCursor(screen);
                break;

            case PointerGesture.Erase:
                workspace.ContinueErase(workspace.Viewport.ScreenToWorld(screen));
                break;

            case PointerGesture.Select:
                workspace.Selection.UpdatePointer(screen, workspace.Viewport.ScreenToWorld(screen), IsShiftHeld);
                SyncCursor(screen);
                break;

            case PointerGesture.Draw:
                workspace.StrokeBuilder.Update(workspace.Viewport.ScreenToWorld(screen), workspace.Viewport.Zoom, IsShiftHeld);
                break;

            default:
                workspace.UpdateHover(screen, overlay.IsPointOverUI(screen));
                SyncCursor(screen);
                break;
        }
    }

    private void OnMouseUp(IMouse sender, MouseButton button)
    {
        if (activeGesture is PointerGesture.None || button != activeButton)
        {
            return;
        }

        PointerGesture completed = activeGesture;
        activeGesture = PointerGesture.None;
        overlay.SetPointerPressed(false);

        switch (completed)
        {
            case PointerGesture.Erase:
                workspace.FinishErase();
                break;

            case PointerGesture.Select:
                workspace.Selection.EndPointer(workspace.Document);
                break;

            case PointerGesture.Draw:
                workspace.CompleteStroke();
                break;
        }

        RefreshHoverAndCursor();
    }

    private void OnMouseScroll(IMouse sender, ScrollWheel wheel)
    {
        if (MathF.Abs(wheel.Y) <= 0.001f)
        {
            return;
        }

        SKPoint pivot = hasPointer ? pointerScreen : new(App.LogicalWidth * 0.5f, App.LogicalHeight * 0.5f);
        if (overlay.IsPointOverUI(pivot))
        {
            return;
        }

        workspace.Viewport.ZoomAt(pivot, MathF.Pow(1.13f, wheel.Y));
    }

    private void OnKeyDown(IKeyboard sender, Key key, int scanCode)
    {
        pressedKeys.Add(key);

        if (key is Key.Space && hasPointer)
        {
            SyncCursor(pointerScreen);
        }

        if (IsPrimaryModifierHeld)
        {
            HandleModifierShortcut(key);

            return;
        }

        switch (key)
        {
            case Key.V:
                SelectTool(ToolKind.Select);
                break;

            case Key.P:
                SelectTool(ToolKind.Pen);
                break;

            case Key.H:
            case Key.M:
            case Key.I:
                SelectTool(ToolKind.Highlighter);
                break;

            case Key.L:
                SelectTool(ToolKind.Line);
                break;

            case Key.A:
                SelectTool(ToolKind.Arrow);
                break;

            case Key.R:
                SelectTool(ToolKind.Rectangle);
                break;

            case Key.O:
                SelectTool(ToolKind.Ellipse);
                break;

            case Key.E:
                SelectTool(ToolKind.Eraser);
                break;

            case Key.B:
                workspace.CycleBackground();
                break;

            case Key.F:
                workspace.FitViewport();
                break;

            case Key.LeftBracket:
                workspace.StepSizeIndex(-1);
                break;

            case Key.RightBracket:
                workspace.StepSizeIndex(1);
                break;

            case Key.Delete:
            case Key.Backspace:
                if (workspace.Selection.HasSelection)
                {
                    workspace.DeleteSelection();
                    RefreshHoverAndCursor();
                }
                else if (IsShiftHeld)
                {
                    CancelActiveGesture();
                    overlay.ClearCanvas(workspace);
                    RefreshHoverAndCursor();
                }
                break;

            case Key.Escape:
                if (overlay.IsThemePopoverOpen)
                {
                    overlay.ClosePopovers();
                    RefreshHoverAndCursor();
                }
                else
                {
                    CancelActiveGesture();
                    workspace.Selection.Clear();
                    RefreshHoverAndCursor();
                }
                break;
        }
    }

    private void OnKeyUp(IKeyboard sender, Key key, int scanCode)
    {
        pressedKeys.Remove(key);

        if (key is Key.Space && hasPointer)
        {
            SyncCursor(pointerScreen);
        }
    }

    private void HandleModifierShortcut(Key key)
    {
        switch (key)
        {
            case Key.Z:
                CancelActiveGesture();

                if (IsShiftHeld)
                {
                    workspace.Redo();
                }
                else
                {
                    workspace.Undo();
                }

                RefreshHoverAndCursor();
                break;

            case Key.Y:
                CancelActiveGesture();
                workspace.Redo();
                RefreshHoverAndCursor();
                break;

            case Key.S:
                overlay.ExportCanvas(workspace);
                break;

            case Key.D:
                workspace.DuplicateSelection();
                break;

            case Key.A:
                CancelActiveGesture();
                workspace.SelectAll();
                RefreshHoverAndCursor();
                break;

            case Key.Number0:
                workspace.ResetViewport();
                break;

            case Key.Equal:
                workspace.StepZoom(1.25f);
                break;

            case Key.Minus:
                workspace.StepZoom(1.0f / 1.25f);
                break;
        }
    }

    private void SelectTool(ToolKind tool)
    {
        CancelActiveGesture();
        workspace.SelectTool(tool);
        RefreshHoverAndCursor();
    }

    private void CancelActiveGesture()
    {
        activeGesture = PointerGesture.None;
        overlay.SetPointerPressed(false);
        workspace.CancelActiveInteractions();
    }

    private void RefreshHoverAndCursor()
    {
        if (!hasPointer)
        {
            return;
        }

        workspace.UpdateHover(pointerScreen, overlay.IsPointOverUI(pointerScreen));
        SyncCursor(pointerScreen);
    }

    private void SyncCursor(SKPoint screenPoint)
    {
        if (mouse is null)
        {
            return;
        }

        SelectionSession selection = workspace.Selection;
        StandardCursor desired;

        if (activeGesture is PointerGesture.UICapture or PointerGesture.Pan || overlay.IsPointOverInteractiveControl(screenPoint))
        {
            desired = StandardCursor.Hand;
        }
        else if (activeGesture is PointerGesture.Erase)
        {
            desired = StandardCursor.Default;
        }
        else if (IsSpaceHeld)
        {
            desired = StandardCursor.Hand;
        }
        else if (selection.ActiveHandle is SelectionHandle.TopLeft or SelectionHandle.BottomRight || selection.HoveredHandle is SelectionHandle.TopLeft or SelectionHandle.BottomRight)
        {
            desired = StandardCursor.NwseResize;
        }
        else if (selection.ActiveHandle is SelectionHandle.TopRight or SelectionHandle.BottomLeft || selection.HoveredHandle is SelectionHandle.TopRight or SelectionHandle.BottomLeft)
        {
            desired = StandardCursor.NeswResize;
        }
        else if (selection.ActiveHandle is SelectionHandle.Move || selection.HoveredHandle is SelectionHandle.Move || (workspace.ActiveTool is ToolKind.Select && selection.HoveredStrokeIndex >= 0))
        {
            desired = StandardCursor.ResizeAll;
        }
        else
        {
            desired = StandardCursor.Default;
        }

        if (desired == appliedCursor)
        {
            return;
        }

        try
        {
            mouse.Cursor.StandardCursor = desired;
            appliedCursor = desired;
        }
        catch (PlatformNotSupportedException)
        {
            // Custom standard cursor shapes may not be supported on all windowing backends.
        }
    }

    private enum PointerGesture
    {
        None,

        UICapture,

        Pan,

        Draw,

        Erase,

        Select
    }
}
