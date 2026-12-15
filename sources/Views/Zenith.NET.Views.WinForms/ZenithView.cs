using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Zenith.NET.Views.WinForms;

public class ZenithView : Control, IZenithView
{
    private SwapChain? swapChain;

    public ZenithView()
    {
        HandleDestroyed += (_, _) => ReleaseResources();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GraphicsContext? GraphicsContext
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;

                ReleaseResources();
            }
        }
    }

    public Texture? Drawable => EnsureResources();

    public TextureLayout PresentLayout => TextureLayout.Present;

    public void Present()
    {
        swapChain?.Present();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (DesignMode)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using LinearGradientBrush brush = new(ClientRectangle, Color.Black, Color.Black, 45.0f, true)
            {
                InterpolationColors = new()
                {
                    Colors = [Color.FromArgb(0x51, 0x2B, 0xD4), Color.FromArgb(0x8A, 0x58, 0xFF), Color.FromArgb(0x00, 0xA4, 0xEF)],
                    Positions = [0.0f, 0.45f, 1.0f]
                },
                WrapMode = WrapMode.TileFlipXY
            };

            e.Graphics.FillRectangle(brush, ClientRectangle);

            using Font font = new(Font.FontFamily, (float)Math.Clamp(ClientRectangle.Height / 15.0, 14.0, 48.0), Font.Style, GraphicsUnit.Pixel);
            using SolidBrush shadow = new(Color.FromArgb(0x66, 0x00, 0x00, 0x00));
            using SolidBrush white = new(Color.FromArgb((int)(0.98 * 255), 0xFF, 0xFF, 0xFF));

            SizeF size = e.Graphics.MeasureString("ZenithView", font, int.MaxValue);
            float x = (ClientRectangle.Width - size.Width) / 2.0f;
            float y = (ClientRectangle.Height - size.Height) / 2.0f;

            e.Graphics.DrawString("ZenithView", font, shadow, x + 1.0f, y + 1.0f);
            e.Graphics.DrawString("ZenithView", font, white, x, y);
        }
    }

    private Texture? EnsureResources()
    {
        if (!IsHandleCreated || GraphicsContext is null || ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return null;
        }

        uint width = (uint)ClientSize.Width;
        uint height = (uint)ClientSize.Height;

        if (swapChain is null || swapChain.Context != GraphicsContext)
        {
            ReleaseResources();
            RecreateHandle();

            swapChain = GraphicsContext.CreateSwapChain(new()
            {
                Surface = Surface.Win32(Handle, width, height),
                Format = IZenithView.Format
            });
        }
        else if (swapChain.Desc.Surface.Width != width || swapChain.Desc.Surface.Height != height)
        {
            swapChain.Resize(width, height);
        }

        return swapChain.Drawable;
    }

    private void ReleaseResources()
    {
        swapChain?.Dispose();
        swapChain = null;
    }
}
