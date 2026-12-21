using System.Drawing;
using TradingPlatform.BusinessLayer.Native;
using TradingPlatform.PresentationLayer.Plugins;
using TradingPlatform.PresentationLayer.Renderers;

namespace ElliottWave.Quantower.Panel;

public sealed class ElliottWaveRenderer : Renderer
{
    private readonly BufferedGraphic bufferedGraphic;
    private readonly Font font = new("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly List<PanelRow> rows = [];
    private readonly List<int> rowTops = [];
    private int boundsWidth = 320;
    private string symbol = "";
    private string period = "";

    public ElliottWaveRenderer(IRenderingNativeControl native)
        : base(native)
    {
        native.MouseDownNative += OnMouseDown;
        bufferedGraphic = new BufferedGraphic(Draw, Refresh, native.DisposeImage, native.IsDisplayed, BufferedGraphicRequiredThreadType.LowPriority);
    }

    public void SetSeries(string symbolName, string periodName)
    {
        symbol = symbolName ?? "";
        period = periodName ?? "";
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
        graphics.Clear(Color.White);
        string? missing = SharedCounts.Missing(symbol, period);
        SharedCount? shared = SharedCounts.Read(symbol, period);
        string empty = missing ?? "No count published.";
        if (missing == "Set the symbol and period. More than one chart is published.")
            empty += " " + string.Join(", ", SharedCounts.Published());
        IReadOnlyList<PanelRow> next = missing is not null || shared is null
            ? [new PanelRow("Empty", empty, null)]
            : PanelChecklist.Rows(shared);
        using var brush = new SolidBrush(Color.Black);
        int y = 8;
        int width = Math.Max(40, boundsWidth - 16);
        var tops = new List<int>();
        foreach (PanelRow row in next)
        {
            tops.Add(y);
            string text = row.Kind + "  " + row.Text;
            SizeF size = graphics.MeasureString(text, font, width);
            graphics.DrawString(text, font, brush, new RectangleF(8, y, width, size.Height));
            y += Math.Max(18, (int)Math.Ceiling(size.Height) + 2);
        }

        tops.Add(y);
        lock (rows)
        {
            rows.Clear();
            rows.AddRange(next);
            rowTops.Clear();
            rowTops.AddRange(tops);
        }
    }

    private void OnMouseDown(NativeMouseEventArgs args)
    {
        PanelRow? row;
        lock (rows)
        {
            int index = -1;
            for (int i = 0; i < rowTops.Count - 1; i++)
            {
                if (args.Y >= rowTops[i] && args.Y < rowTops[i + 1])
                {
                    index = i;
                    break;
                }
            }

            row = index >= 0 && index < rows.Count ? rows[index] : null;
        }
        if (row?.Selection is null)
            return;

        SharedCounts.Select(symbol, period, row.Selection);
        bufferedGraphic.IsDirty = true;
    }
}
