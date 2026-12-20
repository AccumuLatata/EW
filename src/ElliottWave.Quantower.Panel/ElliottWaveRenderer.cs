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

        bufferedGraphic.Resize(bounds.Width, bounds.Height);
        bufferedGraphic.IsDirty = true;
    }

    private void Draw(Graphics graphics)
    {
        graphics.Clear(Color.White);
        string? missing = SharedCounts.Missing(symbol, period);
        SharedCount? shared = SharedCounts.Read(symbol, period);
        IReadOnlyList<PanelRow> next = missing is not null || shared is null
            ? [new PanelRow("Empty", missing ?? "No count published.", null)]
            : PanelChecklist.Rows(shared.Counts.Choose(shared.Slot), shared.LastAtr);
        lock (rows)
        {
            rows.Clear();
            rows.AddRange(next);
        }

        using var brush = new SolidBrush(Color.Black);
        int y = 8;
        foreach (PanelRow row in next)
        {
            graphics.DrawString(row.Kind + "  " + row.Text, font, brush, 8, y);
            y += 18;
        }
    }

    private void OnMouseDown(NativeMouseEventArgs args)
    {
        int index = (args.Y - 8) / 18;
        PanelRow? row;
        lock (rows)
            row = index >= 0 && index < rows.Count ? rows[index] : null;
        if (row?.Selection is null)
            return;

        SharedCounts.Select(symbol, period, row.Selection);
        bufferedGraphic.IsDirty = true;
    }
}
