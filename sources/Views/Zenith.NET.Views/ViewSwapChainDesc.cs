namespace Zenith.NET.Views;

public struct ViewSwapChainDesc
{
    public IZenithView View;

    public PixelFormat Format;

    public uint Width;

    public uint Height;

    public bool IsVerticalSyncEnabled;
}
