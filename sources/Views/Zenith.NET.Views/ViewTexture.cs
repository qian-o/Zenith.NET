namespace Zenith.NET.Views;

public class ViewTexture : GraphicsResource
{
    private readonly ViewBridge bridge;
    private readonly Texture texture;

    internal ViewTexture(ViewBridge bridge, ViewTextureDesc desc) : base(bridge.Context)
    {
        this.bridge = bridge;

        texture = bridge.Context.CreateTexture(new()
        {
            Type = TextureType.Texture2D,
            Format = desc.Format,
            Width = desc.Width,
            Height = desc.Height,
            Depth = 1,
            MipLevels = 1,
            ArrayLayers = 1,
            SampleCount = SampleCount.Count1,
            Usages = TextureUsages.Sampled | TextureUsages.Storage | TextureUsages.ColorAttachment | TextureUsages.TransferDst
        });

        Desc = desc;
    }

    public ViewTextureDesc Desc { get; }

    public void Present()
    {
    }

    public override nint GetNativeObject(NativeObjectType type)
    {
        return 0;
    }

    protected override void SetResourceName(string name)
    {
        texture.Name = name;
    }

    protected override void Destroy()
    {
        texture.Dispose();
    }

    public static implicit operator Texture(ViewTexture texture)
    {
        return texture.texture;
    }
}
