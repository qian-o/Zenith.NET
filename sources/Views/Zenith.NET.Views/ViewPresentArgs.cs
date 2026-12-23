namespace Zenith.NET.Views;

public struct ViewPresentArgs
{
    public GraphicsResource Resource;

    public uint Width;

    public uint Height;

    public double DpiScaleX;

    public double DpiScaleY;

    public TextureLayout Layout;

    public bool Rgba;
}
