namespace Zenith.NET.Views;

public static class Extensions
{
    private static readonly Lock @lock = new();
    private static readonly Dictionary<GraphicsContext, ViewBridge> bridges = [];

    extension(GraphicsContext context)
    {
        public void InitializeView()
        {
            using Lock.Scope _ = @lock.EnterScope();

            if (!bridges.ContainsKey(context))
            {
                bridges[context] = new(context);

                context.Disposing += static (sender, _) =>
                {
                    using Lock.Scope scope = @lock.EnterScope();

                    if (bridges.Remove((GraphicsContext)sender!, out ViewBridge? disposedBridge))
                    {
                        disposedBridge.Dispose();
                    }
                };
            }
        }

        public ViewSwapChain CreateViewSwapChain(ViewSwapChainDesc desc)
        {
            using Lock.Scope _ = @lock.EnterScope();

            if (!bridges.TryGetValue(context, out ViewBridge? bridge))
            {
                throw new InvalidOperationException("The graphics context has not been initialized for View.");
            }

            return new(bridge, desc);
        }
    }
}
