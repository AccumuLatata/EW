using System.Drawing;
using TradingPlatform.BusinessLayer.Native;
using TradingPlatform.PresentationLayer.Plugins;
using TradingPlatform.PresentationLayer.Renderers;

namespace ElliottWave.Quantower.Panel;

public sealed class ElliottWaveRenderer : Renderer
{
    private readonly BufferedGraphic bufferedGraphic;
    private Font font = new("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly List<PanelRow> rows = [];
    private readonly List<int> rowTops = [];
    private int boundsWidth = 320;
    private int fontSize = 12;
    private Color background = Color.FromArgb(28, 28, 30);
    private Color text = Color.FromArgb(245, 245, 245);
    private string symbol = "";
    private string period = "";

    public ElliottWaveRenderer(IRenderingNativeControl native)
        : base(native)
    {
        native.MouseDownNative += OnMouseDown;
        native.MouseMoveNative += OnMouseMove;
        bufferedGraphic = new BufferedGraphic(Draw, Refresh, native.DisposeImage, native.IsDisplayed, BufferedGraphicRequiredThreadType.LowPriority);
    }

    public void SetSeries(string symbolName, string periodName)
    {
        symbol = symbolName ?? "";
        period = periodName ?? "";
    }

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
        string? missing = SharedCounts.Missing(symbol, period);
        SharedCount? shared = SharedCounts.Read(symbol, period);
        string empty = missing ?? "No count published.";
        if (missing == "Set the symbol and period. More than one chart is published.")
            empty += " " + string.Join(", ", SharedCounts.Published());
        IReadOnlyList<PanelRow> next = missing is not null || shared is null
            ? [new PanelRow("Empty", empty, null)]
            : PanelChecklist.Rows(shared);
        using var brush = new SolidBrush(text);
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

    private void OnMouseDown(NativeMouseEventArgs args) => OpenRow(args.Y);

    private void OnMouseMove(NativeMouseEventArgs args)
    {
        PanelRow? row = RowAt(args.Y);
        if (row?.Kind != WaveTree.Kind || row.Selection is null)
            return;
        OpenRow(args.Y);
    }

    private void OpenRow(int y)
    {
        PanelRow? row = RowAt(y);
        if (row is null)
            return;
        if (row.Command is string command)
        {
            SharedCounts.Request(symbol, period, command);
            bufferedGraphic.IsDirty = true;
            return;
        }

        if (row.Kind == "Scenario" && row.ScenarioId is string scenarioId)
        {
            SharedCounts.ChooseScenario(symbol, period, scenarioId);
            bufferedGraphic.IsDirty = true;
            return;
        }

        if (row.Selection is null)
            return;
        if (SharedCounts.Read(symbol, period)?.Selection == row.Selection)
            return;

        SharedCounts.Select(symbol, period, row.Selection);
        bufferedGraphic.IsDirty = true;
    }

    private PanelRow? RowAt(int y)
    {
        lock (rows)
        {
            int index = -1;
            for (int i = 0; i < rowTops.Count - 1; i++)
            {
                if (y >= rowTops[i] && y < rowTops[i + 1])
                {
                    index = i;
                    break;
                }
            }

            return index >= 0 && index < rows.Count ? rows[index] : null;
        }
    }
}
