namespace Zenith.NET.Views;

public static class Extensions
{
    extension(GraphicsContext context)
    {
        public ViewSwapChain CreateViewSwapChain(ViewSwapChainDesc desc)
        {
            return new(context, desc);
        }
    }
}
