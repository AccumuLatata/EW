using System.Drawing;
using TradingPlatform.PresentationLayer.Plugins;
using TradingPlatform.PresentationLayer.Renderers;

namespace ElliottWave.Quantower.Panel;

public sealed class ScreenerRenderer : Renderer
{
    private readonly BufferedGraphic bufferedGraphic;
    private Font font = new("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private int boundsWidth = 480;
    private int fontSize = 12;
    private Color background = Color.FromArgb(28, 28, 30);
    private Color text = Color.FromArgb(245, 245, 245);
    private string sort = "RewardRisk";

    public ScreenerRenderer(IRenderingNativeControl native)
        : base(native)
    {
        bufferedGraphic = new BufferedGraphic(Draw, Refresh, native.DisposeImage, native.IsDisplayed, BufferedGraphicRequiredThreadType.LowPriority);
    }

    public void SetSort(string value) => sort = string.IsNullOrWhiteSpace(value) ? "RewardRisk" : value;

    public void SetAppearance(int size, Color backgroundColor, Color textColor)
    {
        int next = Math.Clamp(size, 8, 32);
        if (fontSize != next)
        {
            font.Dispose();
            font = new Font("Segoe UI", next, FontStyle.Regular, GraphicsUnit.Pixel);
            fontSize = next;
        }

        background = backgroundColor;
        text = textColor;
    }

    public void RedrawBufferedGraphic() => bufferedGraphic.IsDirty = true;

    public override IntPtr Render() => bufferedGraphic.CurrentImage;

    public override void Dispose()
    {
        font.Dispose();
        bufferedGraphic.Dispose();
        base.Dispose();
    }

    public override void OnResize()
    {
        base.OnResize();
        Rectangle bounds = Bounds;
        if (bounds.Width == 0 || bounds.Height == 0)
            return;

        boundsWidth = bounds.Width;
        bufferedGraphic.Resize(bounds.Width, bounds.Height);
        bufferedGraphic.IsDirty = true;
    }

    private void Draw(Graphics graphics)
    {
        graphics.Clear(background);
        using var brush = new SolidBrush(text);
        int y = 8;
        int width = Math.Max(40, boundsWidth - 16);
        graphics.DrawString("Symbol Period Degree Wave Share Trend Target Exit R/R", font, brush, 8, y);
        y += (int)graphics.MeasureString("Symbol", font).Height + 4;
        IReadOnlyList<ScreenerRow> rows = Screener.Rows(sort);
        if (rows.Count == 0)
        {
            graphics.DrawString("No count published.", font, brush, 8, y);
            return;
        }

        foreach (ScreenerRow row in rows)
        {
            string line = Screener.Format(row, Screener.PriceFormat(row.Symbol, row.Period));
            SizeF size = graphics.MeasureString(line, font, width);
            graphics.DrawString(line, font, brush, new RectangleF(8, y, width, size.Height));
            y += (int)Math.Ceiling(size.Height) + 2;
        }
    }

    private void Refresh(Rectangle bounds)
    {
    }
}
