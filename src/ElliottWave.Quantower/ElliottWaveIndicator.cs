using System.Drawing;
using System.Drawing.Drawing2D;
using ElliottWave;
using TradingPlatform.BusinessLayer;

namespace ElliottWave.Quantower;

/// <summary>
/// Chart indicator. The count is calculated in ElliottWave.Core and painted here.
/// Counts update when a bar closes. Fibonacci levels and channels are off until the user turns them on.
/// </summary>
public sealed class ElliottWaveIndicator : Indicator
{
    private const string NoAlternate = "No diverse alternate in this window.";

    private readonly AnalysisCache cache = new();
    private ChartScene? scene;
    private bool dirty = true;
    private string builtSignature = "";
    private Font? font;
    private Pen? impulsePen;
    private Pen? fibPen;
    private Pen? channelPen;
    private Pen? invalidationPen;
    private Pen? targetPen;
    private Pen? hollowPen;
    private Brush? labelBrush;

    [InputParameter("Count", 10, variants: new object[]
    {
        "Primary", CountSlot.Primary,
        "Alternate", CountSlot.Alternate,
    })]
    public CountSlot Shown { get; set; } = CountSlot.Primary;

    [InputParameter("Show fibs", 20)]
    public bool ShowFibs { get; set; }

    [InputParameter("Show channels", 30)]
    public bool ShowChannels { get; set; }

    [InputParameter("Show reasoning", 40)]
    public bool ShowReasoning { get; set; }

    [InputParameter("Show invalidation", 41)]
    public bool ShowInvalidation { get; set; } = true;

    [InputParameter("Show targets", 42)]
    public bool ShowTargets { get; set; }

    [InputParameter("ATR length", 50, 1, 200, 1, 0)]
    public int AtrLength { get; set; } = 14;

    [InputParameter("ATR multiple", 60, 0.2, 10, 0.1, 1)]
    public double AtrMultiple { get; set; } = 1.5;

    [InputParameter("Window bars", 70, 50, 5000, 10, 0)]
    public int WindowBars { get; set; } = 400;

    [InputParameter("Max swing step", 80, 1, 11, 2, 0)]
    public int MaxSwingStep { get; set; } = 5;

    [InputParameter("Anchor degree", 90, variants: new object[]
    {
        "Submicro",
        "Micro",
        "Subminuette",
        "Minuette",
        "Minute",
        "Minor",
        "Intermediate",
        "Primary",
        "Cycle",
        "Supercycle",
        "Grand Supercycle",
    })]
    public string AnchorDegree { get; set; } = "Minute";

    [InputParameter("Depth", 100, 1, 4, 1, 0)]
    public int Depth { get; set; } = 3;

    [InputParameter("Alert on invalidation", 110)]
    public bool AlertOnInvalidation { get; set; }

    [InputParameter("Alert on wave complete", 120)]
    public bool AlertOnWaveComplete { get; set; }

    public ElliottWaveIndicator()
    {
        Name = "Elliott Wave";
        Description = "Orthodox impulse count with a primary and an alternate. Fibs and channels are the guideline evidence.";
        SeparateWindow = false;
        AddLineSeries("Elliott", Color.Transparent, 1, LineStyle.Solid);
    }

    protected override void OnInit()
    {
        dirty = true;
        font = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Pixel);
        impulsePen = new Pen(Color.DeepSkyBlue, 2f);
        fibPen = new Pen(Color.FromArgb(170, Color.Goldenrod), 1f);
        channelPen = new Pen(Color.FromArgb(180, Color.MediumPurple), 1f) { DashStyle = DashStyle.Dash };
        invalidationPen = new Pen(Color.FromArgb(160, Color.OrangeRed), 1f) { DashStyle = DashStyle.Dot };
        targetPen = new Pen(Color.FromArgb(200, Color.SeaGreen), 1f) { DashStyle = DashStyle.Dash };
        hollowPen = new Pen(Color.DeepSkyBlue, 1.5f);
        labelBrush = new SolidBrush(Color.DeepSkyBlue);
    }

    protected override void OnUpdate(UpdateArgs args)
    {
        if (args.Reason == UpdateReason.NewTick)
        {
            if (HistoricalData.Count > 0
                && HistoricalData[HistoricalData.Count - 1, SeekOriginHistory.Begin] is HistoryItemBar tick)
            {
                cache.OnTick(tick.Close, SymbolName(), PeriodName());
                if (AlertOnInvalidation)
                    Publish(cache.Pending);
            }

            return;
        }

        dirty = true;
        SetValue(double.NaN);
    }

    public override void OnPaintChart(PaintChartEventArgs args)
    {
        double tick = Symbol != null && Symbol.TickSize > 0 ? Symbol.TickSize : 0.01;
        string signature = $"{Shown}|{ShowFibs}|{ShowChannels}|{ShowReasoning}|{ShowInvalidation}|{ShowTargets}|{AtrLength}|{AtrMultiple}|{WindowBars}|{MaxSwingStep}|{AnchorDegree}|{Depth}|{tick}|{HistoricalData.Count}";
        if (dirty || signature != builtSignature)
        {
            Rebuild();
            dirty = false;
            builtSignature = signature;
        }

        if (scene is null || CurrentChart?.MainWindow is null)
            return;

        Graphics graphics = args.Graphics;
        var window = CurrentChart.MainWindow;
        var converter = window.CoordinatesConverter;
        RectangleF previousClip = graphics.ClipBounds;
        graphics.SetClip(window.ClientRectangle);
        try
        {
            foreach (ChartLine line in scene.Lines)
            {
                Pen? pen = PenFor(line.Kind);
                if (pen is null)
                    continue;

                graphics.DrawLine(
                    pen,
                    (float)converter.GetChartX(line.Time1),
                    (float)converter.GetChartY(line.Price1),
                    (float)converter.GetChartX(line.Time2),
                    (float)converter.GetChartY(line.Price2));
            }

            if (font is not null && labelBrush is not null)
            {
                foreach (ChartLabel label in scene.Labels)
                {
                    float x = (float)converter.GetChartX(label.Time);
                    float y = (float)converter.GetChartY(label.Price) + (label.Above ? -16 : 4);
                    if (label.Hollow && hollowPen is not null)
                        graphics.DrawEllipse(hollowPen, x - 3, y - 3, 6, 6);
                    graphics.DrawString(label.Text, font, labelBrush, x, y);
                }

                if (!string.IsNullOrEmpty(scene.Reasoning))
                {
                    graphics.DrawString(
                        scene.Reasoning,
                        font,
                        labelBrush,
                        window.ClientRectangle.Left + 8,
                        window.ClientRectangle.Top + 8);
                }
            }
        }
finally
            {
                graphics.SetClip(previousClip);
            }
    }

    private void Rebuild()
    {
        var bars = new List<Bar>(HistoricalData.Count);
        for (int i = 0; i < HistoricalData.Count; i++)
        {
            if (HistoricalData[i, SeekOriginHistory.Begin] is not HistoryItemBar item)
                continue;

            bars.Add(new Bar(bars.Count, item.TimeLeft, item.Open, item.High, item.Low, item.Close, item.Volume));
        }

        double tickSize = Symbol != null && Symbol.TickSize > 0 ? Symbol.TickSize : 0.01;
        cache.OnBarClose(
            bars,
            new AnalysisRequest(AtrLength, AtrMultiple, WindowBars, MaxSwingStep, Depth, AnchorDegree, tickSize, LastBarForming: true),
            SymbolName(),
            PeriodName());
        if (AlertOnWaveComplete)
            Publish(cache.Pending);

        CountSet selection = cache.Counts;

        Pattern? count = selection.Choose(Shown);
        string? empty = Shown == CountSlot.Alternate && selection.Alternate is null
            ? NoAlternate
            : null;
        scene = SceneBuilder.Build(
            count,
            new SceneOptions(ShowFibs, ShowChannels, ShowReasoning, ShowInvalidation, ShowTargets),
            empty,
            selection.Notice);
    }

    private Pen? PenFor(StrokeKind kind) => kind switch
    {
        StrokeKind.Impulse => impulsePen,
        StrokeKind.Fibonacci => fibPen,
        StrokeKind.Channel => channelPen,
        StrokeKind.Invalidation => invalidationPen,
        StrokeKind.Target => targetPen,
        _ => impulsePen,
    };

    private void Publish(IReadOnlyList<AlertFlag> alerts)
    {
        foreach (AlertFlag alert in alerts)
            Core.Instance.Alert(alert.Message, SymbolName());
    }

    private string SymbolName() => Symbol?.Name ?? "";

    private string PeriodName() => HistoricalData.Aggregation.ToString();
}
