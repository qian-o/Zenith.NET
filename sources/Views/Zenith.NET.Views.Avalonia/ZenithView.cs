using Avalonia.Controls;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    bool IZenithView.CanPresent => Bounds.Width > 0.0 && Bounds.Height > 0.0;
}
