using Microsoft.UI.Xaml.Controls;

namespace Zenith.NET.Views.WinUI;

public partial class ZenithView : SwapChainPanel, IZenithView
{
    public partial void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits);
}
