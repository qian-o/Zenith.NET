using System.ComponentModel;
using System.Drawing.Drawing2D;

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
                ReleaseResources();

                field = value;

                Invalidate();
            }
        }
    }

    public event EventHandler<PresentingEventArgs>? Presenting;

    public void Present()
    {
        if (GraphicsContext is null || Presenting is null || ClientSize.Width <= 0 || ClientSize.Height <= 0 || !IsHandleCreated)
        {
            return;
        }

        uint width = (uint)ClientSize.Width;
        uint height = (uint)ClientSize.Height;

        if (swapChain is null)
        {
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

        Presenting?.Invoke(this, new(GraphicsContext, swapChain.Drawable, TextureLayout.Present));

        swapChain?.Present();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (DesignMode && ClientRectangle.Width > 1 && ClientRectangle.Height > 1)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using SolidBrush backgroundBrush = new(Color.FromArgb(0x11, 0x13, 0x18));
            e.Graphics.FillRectangle(backgroundBrush, ClientRectangle);

            using Pen borderPen = new(Color.FromArgb(0x26, 0x2B, 0x36), 1.0f);
            e.Graphics.DrawRectangle(borderPen, 0.5f, 0.5f, ClientRectangle.Width - 1.0f, ClientRectangle.Height - 1.0f);

            float iconSize = Math.Min(Math.Min(ClientRectangle.Width, ClientRectangle.Height) * 0.4f, 128.0f);
            float scale = iconSize / 512.0f;
            float offsetX = (ClientRectangle.Width - iconSize) / 2.0f;
            float offsetY = (ClientRectangle.Height - iconSize) / 2.0f;

            using Pen bracketPen = new(Color.FromArgb(0x2A, 0xB4, 0xF7), 40.0f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            using Pen markPen = new(Color.FromArgb(0x0B, 0x79, 0xF7), 40.0f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            GraphicsState state = e.Graphics.Save();

            using Matrix transform = new(scale, 0.0f, 0.0f, scale, offsetX, offsetY);
            e.Graphics.MultiplyTransform(transform);

            e.Graphics.DrawLines(bracketPen, (ReadOnlySpan<PointF>)[new(156.0f, 82.8f), new(56.0f, 256.0f), new(156.0f, 429.2f)]);
            e.Graphics.DrawLines(bracketPen, (ReadOnlySpan<PointF>)[new(356.0f, 82.8f), new(456.0f, 256.0f), new(356.0f, 429.2f)]);
            e.Graphics.DrawLines(markPen, (ReadOnlySpan<PointF>)[new(156.0f, 82.8f), new(356.0f, 82.8f), new(156.0f, 429.2f), new(356.0f, 429.2f)]);

            e.Graphics.Restore(state);
        }
    }

    private void ReleaseResources()
    {
        swapChain?.Dispose();
        swapChain = null;
    }
}
