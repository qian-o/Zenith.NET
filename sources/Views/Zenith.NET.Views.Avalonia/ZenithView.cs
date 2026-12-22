using Avalonia.Controls;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    GraphicsResource? IZenithView.BeginPresent(GraphicsContext context, out uint width, out uint height, out bool rgba, out TextureLayout finalLayout)
    {
        throw new NotImplementedException();
    }

    void IZenithView.EndPresent()
    {
        throw new NotImplementedException();
    }
}
