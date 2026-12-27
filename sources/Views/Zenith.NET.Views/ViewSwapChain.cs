namespace Zenith.NET.Views;

public class ViewSwapChain : GraphicsResource
{
    internal ViewSwapChain(GraphicsContext context, ViewSwapChainDesc desc) : base(context)
    {
        desc.View.Initialize(new(context, desc.Format, OnPresentToBuffer, OnPresentToTexture, OnResize));

        Desc = desc;
    }

    public ViewSwapChainDesc Desc { get; }

    public Texture Drawable => throw new NotImplementedException();

    public void Present(params ReadOnlySpan<Submission> waits)
    {
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override void SetResourceName(string name)
    {
    }

    protected override void Destroy()
    {
    }

    private void OnPresentToBuffer(Buffer buffer)
    {
    }

    private void OnPresentToTexture(Texture texture, TextureLayout layout)
    {
    }

    private void OnResize(uint width, uint height)
    {
    }
}
