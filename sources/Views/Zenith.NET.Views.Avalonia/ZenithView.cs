using Avalonia.Controls;

namespace Zenith.NET.Views.Avalonia;

public class ZenithView : Control, IZenithView
{
    public GraphicsResource? BeginPresent(GraphicsContext context, out uint width, out uint height, out bool rgba, out TextureLayout finalLayout)
    {
        throw new NotImplementedException();
    }

    public void EndPresent()
    {
        throw new NotImplementedException();
    }
}
