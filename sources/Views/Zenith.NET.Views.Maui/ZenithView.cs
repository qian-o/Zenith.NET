namespace Zenith.NET.Views.Maui;

public class ZenithView : View, IZenithView
{
    public void Present(Texture texture, TextureLayout layout, params ReadOnlySpan<Submission> waits)
    {
        if (Handler?.PlatformView is MauiZenithView platformView)
        {
            platformView.Present(texture, layout, waits);
        }
        else
        {
            foreach (Submission wait in waits)
            {
                wait.Wait();
            }
        }
    }
}
