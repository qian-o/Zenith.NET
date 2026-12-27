namespace Zenith.NET.Views;

public interface IZenithView
{
    void Initialize(ViewChannel channel);

    void Present();

    void Release();
}
