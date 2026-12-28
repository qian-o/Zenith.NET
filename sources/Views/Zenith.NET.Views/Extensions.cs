using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Zenith.NET.Views;

public static class Extensions
{
    private static readonly Lock @lock = new();
    private static readonly Dictionary<GraphicsContext, ViewBridge> bridges = [];

    extension(GraphicsContext context)
    {
        public void InitializeViews()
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
    }

    extension(bool result)
    {
        internal void Success()
        {
            if (!result)
            {
                Debug.WriteLine($"Win32 call failed with error 0x{Marshal.GetLastPInvokeError():X8}.");
            }
        }
    }

    extension(int result)
    {
        internal void Success()
        {
            if (result < 0)
            {
                Debug.WriteLine($"Direct3D call failed with HRESULT 0x{result:X8}.");
            }
        }
    }

    internal static ViewBridge GetBridge(GraphicsContext context)
    {
        using Lock.Scope _ = @lock.EnterScope();

        if (!bridges.TryGetValue(context, out ViewBridge? bridge))
        {
            throw new InvalidOperationException("The graphics context has not been initialized for views.");
        }

        return bridge;
    }
}
