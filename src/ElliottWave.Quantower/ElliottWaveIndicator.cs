using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using ElliottWave;
using TradingPlatform.BusinessLayer;
using TradingPlatform.BusinessLayer.Chart;
using TradingPlatform.BusinessLayer.Native;

namespace ElliottWave.Quantower;

/// <summary>
/// Chart indicator. The count is calculated in ElliottWave.Core and painted here.
/// Counts update when a bar closes. Fibonacci levels stay off until the user turns them on. Channels start on.
/// </summary>
public sealed class ElliottWaveIndicator : Indicator
{
    private const string NoAlternate = "No diverse alternate in this window.";

    private readonly AnalysisCache cache = new();
    private readonly Dictionary<string, Brush> degreeBrushes = [];
    private ChartScene? scene;
    private IReadOnlyList<Bar> drawnBars = [];
    private string analysisSignature = "";
    private bool pendingHold;
    private bool pendingNext;
    private bool pendingSave;
    private bool pendingScenarioHold;
    private bool pendingDelete;
    private bool movingPivot;
    private int holdRevision;
    private bool chartClaimed;
    private string claimedChartId = "";
    private string displaySignature = "";
    private ChartPreset appliedPreset = ChartPreset.Intraday;
    private bool presetReady;
    private bool presetChanged;
    private string actionNotice = "";
    private string pointerNotice = "";
    private PointerMode seenPointer = PointerMode.Off;
    private bool pointerChangedByClick;
    private bool menuActed;
    private int drawnHistoryCount = -1;
    private string? appliedDegreeText;
    private string? appliedDegreeChecks;
    private Font? font;
    private int drawnFontSize;
    private Pen? impulsePen;
    private Pen? fibPen;
    private Pen? channelPen;
    private Pen? invalidationPen;
    private Pen? targetPen;
    private Pen? clusterPen;
    private Pen? hollowPen;
    private Brush? labelBrush;
    private Brush? targetBrush;
    private Brush? clusterBrush;

    [InputParameter("Count", 10, variants: new object[]
    {
        "Primary", CountSlot.Primary,
        "Preferred", CountSlot.Primary,
        "Alternate", CountSlot.Alternate,
    })]
    public CountSlot Shown { get; set; } = CountSlot.Primary;

    [InputParameter("Lattice count", 11)]
    public string LatticeCount { get; set; } = "";

    [InputParameter("Show fibs", 20)]
    public bool ShowFibs { get; set; }

    [InputParameter("Show channels", 30)]
    public bool ShowChannels { get; set; } = true;

    [InputParameter("Channel degree", 31, variants: new object[]
    {
        "Top", ChannelDegree.Top,
        "All visible", ChannelDegree.AllVisible,
    })]
    public ChannelDegree ChannelDegree { get; set; } = ChannelDegree.Top;

    [InputParameter("Show wave lines", 32)]
    public bool ShowWaveLines { get; set; } = true;

    [InputParameter("Minimum wave pixels", 33, 0, 400, 1, 0)]
    public int MinimumWavePixels { get; set; } = WaveDensity.MinimumWavePixels;

    [InputParameter("Show chart reading", 39)]
    public bool ShowChartReading { get; set; } = true;

    [InputParameter("Show reasoning", 40)]
    public bool ShowReasoning { get; set; }

    [InputParameter("Show invalidation", 41)]
    public bool ShowInvalidation { get; set; } = true;

    [InputParameter("Show targets", 42, variants: new object[]
    {
        "Off", TargetMode.Off,
        "Selected", TargetMode.Selected,
        "Clusters", TargetMode.Clusters,
        "Both", TargetMode.Both,
    })]
    public TargetMode ShowTargets { get; set; }

    [InputParameter("Show context", 44)]
    public bool ShowContext { get; set; } = true;

    [InputParameter("Hover evidence", 45)]
    public bool HoverEvidence { get; set; } = true;

    [InputParameter("Font size", 43, 8, 32, 1, 0)]
    public int FontSize { get; set; } = 14;

    [InputParameter("Label plate", 46)]
    public Color LabelPlate { get; set; } = Color.FromArgb(230, 28, 28, 30);

    [InputParameter("Label text", 47)]
    public Color LabelText { get; set; } = Color.FromArgb(245, 245, 245);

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
        "Submicro", "Submicro",
        "Micro", "Micro",
        "Subminuette", "Subminuette",
        "Minuette", "Minuette",
        "Minute", "Minute",
        "Minor", "Minor",
        "Intermediate", "Intermediate",
        "Primary", "Primary",
        "Cycle", "Cycle",
        "Supercycle", "Supercycle",
        "Grand Supercycle", "Grand Supercycle",
    })]
    public string AnchorDegree { get; set; } = "Minute";

    [InputParameter("Depth", 100, 1, 5, 1, 0)]
    public int Depth { get; set; } = 3;

    [InputParameter("Preset", 105, variants: new object[]
    {
        "Intraday", ChartPreset.Intraday,
        "Swing", ChartPreset.Swing,
        "All", ChartPreset.All,
        "Custom", ChartPreset.Custom,
    })]
    public ChartPreset Preset { get; set; } = ChartPreset.Intraday;

    [InputParameter("Window mode", 106, variants: new object[]
    {
        "Chart", WindowMode.Chart,
        "Last N bars", WindowMode.LastNBars,
        "Regular session", WindowMode.RegularSession,
    })]
    public WindowMode WindowMode { get; set; } = WindowMode.LastNBars;

    [InputParameter("Session start", 107)]
    public string SessionStart { get; set; } = "09:30";

    [InputParameter("Session end", 108)]
    public string SessionEnd { get; set; } = "16:00";

    [InputParameter("Session time zone", 109)]
    public string SessionTimeZone { get; set; } = "America/New_York";

    [InputParameter("Show counted degrees", 115)]
    public bool ShowCountedDegrees { get; set; } = true;

    [InputParameter("Degree Submicro", 116)]
    public bool DegreeSubmicro { get; set; }

    [InputParameter("Degree Micro", 117)]
    public bool DegreeMicro { get; set; }

    [InputParameter("Degree Subminuette", 118)]
    public bool DegreeSubminuette { get; set; } = true;

    [InputParameter("Degree Minuette", 119)]
    public bool DegreeMinuette { get; set; } = true;

    [InputParameter("Degree Minute", 121)]
    public bool DegreeMinute { get; set; } = true;

    [InputParameter("Degree Minor", 122)]
    public bool DegreeMinor { get; set; }

    [InputParameter("Degree Intermediate", 123)]
    public bool DegreeIntermediate { get; set; }

    [InputParameter("Degree Primary", 124)]
    public bool DegreePrimary { get; set; }

    [InputParameter("Degree Cycle", 125)]
    public bool DegreeCycle { get; set; }

    [InputParameter("Degree Supercycle", 126)]
    public bool DegreeSupercycle { get; set; }

    [InputParameter("Degree Grand Supercycle", 127)]
    public bool DegreeGrandSupercycle { get; set; }

    [InputParameter("Visible degrees", 128)]
    public string VisibleDegrees { get; set; } = ChartPresets.IntradayVisible;

    [InputParameter("Alert on invalidation", 110)]
    public bool AlertOnInvalidation { get; set; }

    [InputParameter("Alert on wave complete", 120)]
    public bool AlertOnWaveComplete { get; set; }

    [InputParameter("Pinned origin UTC", 130)]
    public string PinnedOriginUtc { get; set; } = "";

    [InputParameter("Forced pivots UTC", 131)]
    public string ForcedPivotsUtc { get; set; } = "";

    [InputParameter("Pointer", 132, variants: new object[]
    {
        "Off", PointerMode.Off,
        "Pin origin", PointerMode.PinOrigin,
        "Force pivot", PointerMode.ForcePivot,
        "Deepen wave", PointerMode.DeepenWave,
        "Mark analyst pivot", PointerMode.MarkAnalystPivot,
        "Move held pivot", PointerMode.MovePivot,
    })]
    public PointerMode Pointer { get; set; } = PointerMode.Off;

    [InputParameter("Hold", 133, variants: new object[]
    {
        "Off", HoldMenu.Off,
        "Hold shown count", HoldMenu.HoldShown,
        "Release hold", HoldMenu.ReleaseHold,
        "Hold next count", HoldMenu.HoldNext,
    })]
    public HoldMenu Hold { get; set; } = HoldMenu.Off;

    [InputParameter("Scenario", 134, variants: new object[]
    {
        "Off", ScenarioMenu.Off,
        "Save shown count as scenario", ScenarioMenu.SaveScenario,
        "Hold saved scenario", ScenarioMenu.HoldScenario,
        "Delete scenario", ScenarioMenu.DeleteScenario,
    })]
    public ScenarioMenu Scenario { get; set; } = ScenarioMenu.Off;

    [InputParameter("Clear", 135, variants: new object[]
    {
        "Off", ClearMenu.Off,
        "Unpin", ClearMenu.Unpin,
        "Clear forced pivots", ClearMenu.ClearForced,
        "Clear analyst pivots", ClearMenu.ClearAnalystPivots,
    })]
    public ClearMenu ClearAction { get; set; } = ClearMenu.Off;

    [InputParameter("Hold text", 166)]
    public string HoldText { get; set; } = "";

    [InputParameter("Frame period", 167)]
    public string FramePeriod { get; set; } = "";

    [InputParameter("Frame snapshot", 168)]
    public string FrameSnapshot { get; set; } = "";

    [InputParameter("Chart id", 169)]
    public string ChartId { get; set; } = "";

    [InputParameter("Scenario id", 170)]
    public string ScenarioId { get; set; } = "";

    [InputParameter("Scenario text", 171)]
    public string ScenarioText { get; set; } = "";

    [InputParameter("Change log", 172)]
    public string ChangeLogText { get; set; } = "";

    [InputParameter("Log scale", 155)]
    public bool LogScale { get; set; }

    [InputParameter("Analyst mode", 161)]
    public bool AnalystMode { get; set; }

    [InputParameter("Analyst family", 162)]
    public string AnalystFamily { get; set; } = "Impulse";

    [InputParameter("Analyst pivots UTC", 163)]
    public string AnalystPivotsUtc { get; set; } = "";

    [InputParameter("Span start UTC", 164)]
    public string SpanStartUtc { get; set; } = "";

    [InputParameter("Span end UTC", 165)]
    public string SpanEndUtc { get; set; } = "";

    [InputParameter("Deepen selected wave", 156)]
    public bool DeepenSelectedWave { get; set; }

    [InputParameter("Deepened wave origin UTC", 157)]
    public string DeepenOriginUtc { get; set; } = "";

    [InputParameter("Deepened wave end UTC", 158)]
    public string DeepenEndUtc { get; set; } = "";

    [InputParameter("Deepened count", 159, variants: new object[]
    {
        "Primary", CountSlot.Primary,
        "Alternate", CountSlot.Alternate,
    })]
    public CountSlot DeepenSlot { get; set; } = CountSlot.Primary;

    [InputParameter("Deepened wave family", 160)]
    public string DeepenFamily { get; set; } = "";

    [InputParameter("Bias", 140, variants: new object[]
    {
        "Off", BiasMode.Off,
        "With higher timeframe", BiasMode.WithHigherTimeframe,
        "Against higher timeframe", BiasMode.AgainstHigherTimeframe,
    })]
    public BiasMode Bias { get; set; } = BiasMode.Off;

    [InputParameter("Higher multiple", 141, 2, 100, 1, 0)]
    public int HigherMultiple { get; set; } = 15;

    [InputParameter("Profile", 150, variants: new object[]
    {
        "Orthodox", AnalysisProfile.Orthodox,
        "Strict", AnalysisProfile.Strict,
    })]
    public AnalysisProfile Profile { get; set; } = AnalysisProfile.Orthodox;

    [InputParameter("Strict S-1", 151)]
    public bool StrictS1 { get; set; }

    [InputParameter("Strict S-2", 152)]
    public bool StrictS2 { get; set; }

    [InputParameter("Strict S-3", 153)]
    public bool StrictS3 { get; set; }

    [InputParameter("Strict S-4", 154)]
    public bool StrictS4 { get; set; }

    [InputParameter("Strict S-5", 155)]
    public bool StrictS5 { get; set; }

    private bool mouseHooked;
    private bool hoverActive;
    private float hoverX;
    private IReadOnlyList<HoverLabel> lastHoverLabels = [];
    private IReadOnlyList<HoverLine> lastHoverLines = [];
    private float hoverY;

    public ElliottWaveIndicator()
    {
        Name = "Elliott Wave";
        Description = "Orthodox impulse count with a primary and an alternate. Fibs and channels are the guideline evidence.";
        SeparateWindow = false;
        LineSeries series = AddLineSeries("Elliott", Color.Transparent, 1, LineStyle.Solid);
        series.Visible = false;
    }

    public override IList<SettingItem> Settings
    {
        get => base.Settings;
        set
        {
            RewriteLegacyShowTargets(value);
            object? savedPointer = value?.GetItemByPath("Pointer")?.Value;
            base.Settings = value;
            AdoptShiftedPointer(savedPointer);
            AdoptShiftedPointer(Pointer);
        }
    }

    private static void RewriteLegacyShowTargets(IList<SettingItem>? settings)
    {
        if (settings?.GetItemByPath("Show targets") is not SettingItem item)
            return;
        if (item.Value is TargetMode)
            return;
        if (TargetModes.TryRead(item.Value, out TargetMode mode))
            item.Value = mode;
    }

    public override string ShortName => "Elliott Wave";

    protected override void OnInit()
    {
        try
        {
            CreateResources();
        }
        catch (Exception ex)
        {
            LogError(ex);
        }
    }

    private void CreateResources()
    {
        int size = Math.Clamp(FontSize, 8, 32);
        if (font is null || drawnFontSize != size)
        {
            font?.Dispose();
            font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
            drawnFontSize = size;
        }

        if (impulsePen is not null)
            return;

        impulsePen = new Pen(Color.DeepSkyBlue, 2f);
        fibPen = new Pen(Color.FromArgb(170, Color.Goldenrod), 1f);
        channelPen = new Pen(Color.FromArgb(180, Color.MediumPurple), 1f) { DashStyle = DashStyle.Dash };
        invalidationPen = new Pen(Color.FromArgb(160, Color.OrangeRed), 1f) { DashStyle = DashStyle.Dot };
        targetPen = new Pen(Color.FromArgb(220, Color.SeaGreen), 1.5f);
        targetBrush = new SolidBrush(Color.FromArgb(50, Color.SeaGreen));
        clusterPen = new Pen(Color.FromArgb(120, Color.SeaGreen), 1f);
        clusterBrush = new SolidBrush(Color.FromArgb(24, Color.SeaGreen));
        hollowPen = new Pen(Color.DeepSkyBlue, 1.5f);
        labelBrush = new SolidBrush(Color.DeepSkyBlue);
        degreeBrushes["Submicro"] = new SolidBrush(Color.DarkGray);
        degreeBrushes["Micro"] = new SolidBrush(Color.Gray);
        degreeBrushes["Subminuette"] = new SolidBrush(Color.CadetBlue);
        degreeBrushes["Minuette"] = new SolidBrush(Color.DeepSkyBlue);
        degreeBrushes["Minute"] = new SolidBrush(Color.DodgerBlue);
        degreeBrushes["Minor"] = new SolidBrush(Color.MediumPurple);
        degreeBrushes["Intermediate"] = new SolidBrush(Color.DarkOrange);
        degreeBrushes["Primary"] = new SolidBrush(Color.OrangeRed);
        degreeBrushes["Cycle"] = new SolidBrush(Color.Firebrick);
        degreeBrushes["Supercycle"] = new SolidBrush(Color.Brown);
        degreeBrushes["Grand Supercycle"] = new SolidBrush(Color.Maroon);
        HookMouse();
    }

    private void HookMouse()
    {
        if (!mouseHooked && CurrentChart != null)
        {
            CurrentChart.MouseDown += OnChartMouseDown;
            CurrentChart.MouseMove += OnChartMouseMove;
            CurrentChart.MouseLeave += OnChartMouseLeave;
            mouseHooked = true;
        }
    }

    public override void Dispose()
    {
        if (mouseHooked && CurrentChart != null)
        {
            CurrentChart.MouseDown -= OnChartMouseDown;
            CurrentChart.MouseMove -= OnChartMouseMove;
            CurrentChart.MouseLeave -= OnChartMouseLeave;
        }

        mouseHooked = false;
        if (chartClaimed)
            SharedCounts.ReleaseChartId(claimedChartId);
        chartClaimed = false;
        base.Dispose();
    }

    protected override void OnUpdate(UpdateArgs args)
    {
        if (HistoricalData is null)
            return;

        if (args.Reason == UpdateReason.NewTick)
        {
            if (HistoricalData.Count > 0
                && HistoricalData[HistoricalData.Count - 1, SeekOriginHistory.Begin] is HistoryItemBar tick)
            {
                cache.OnTick(tick.Close, SymbolName(), PeriodName());
                if (cache.HoldEnded)
                {
                    HoldText = "";
                    ScenarioId = "";
                    cache.SelectScenario("");
                    ScenarioText = cache.ScenarioText;
                    ChangeLogText = cache.ChangeLogText;
                    holdRevision = cache.HoldRevision;
                }

                if (AlertOnInvalidation)
                    Publish(cache.Pending);
            }

            return;
        }
    }

    public override void OnPaintChart(PaintChartEventArgs args)
    {
        Graphics? owned = null;
        try
        {
            if (args is null)
                return;

            if (args.Graphics is null)
            {
                owned = GraphicsFromHdc(args);
                if (owned is not null)
                    args.Graphics = owned;
            }

            if (args.Graphics is null)
            {
                LogOnce("Elliott Wave paint: no graphics surface.");
                return;
            }

            LogOnce("Elliott Wave paint.");
            PaintCount(args);
        }
        catch (Exception ex)
        {
            LogError(ex);
            if (ShowChartReading)
                DrawStatus(args, "Elliott Wave: " + ex.GetType().Name + ": " + ex.Message);
        }
        finally
        {
            owned?.Dispose();
        }
    }

    private void PaintCount(PaintChartEventArgs args)
    {
        if (args?.Graphics is null)
            return;

        CreateResources();
        HookMouse();
        if (HistoricalData is null)
        {
            if (ShowChartReading)
                DrawStatus(args, "Elliott Wave: history is not ready.");
            return;
        }

        if (HistoricalData.Count != drawnHistoryCount)
        {
            actionNotice = "";
            drawnHistoryCount = HistoricalData.Count;
        }

        ApplyPreset();
        ApplyPointer();
        ApplyDeepen();
        ApplyPanelAction();
        double tick = Symbol != null && Symbol.TickSize > 0 ? Symbol.TickSize : 0.01;
        string analysis = AnalysisSignature.Build(
            AtrLength,
            AtrMultiple,
            WindowBars,
            MaxSwingStep,
            AnchorDegree,
            Depth,
            Preset,
            WindowMode,
            SessionStart,
            SessionEnd,
            SessionTimeZone,
            tick,
            HistoricalData.Count,
            PinnedOriginUtc,
            ForcedPivotsUtc,
            Bias,
            HigherMultiple,
            Profile,
            StrictS1,
            StrictS2,
            StrictS3,
            StrictS4,
            StrictS5,
            DeepenSelectedWave ? DeepenOriginUtc : "",
            DeepenSelectedWave ? DeepenEndUtc : "",
            DeepenSelectedWave ? DeepenSlot.ToString() : "",
            DeepenSelectedWave ? DeepenFamily : "",
            LogScale,
            AnalystMode,
            AnalystMode ? AnalystFamily : "",
            AnalystMode ? AnalystPivotsUtc : "",
            SpanStartUtc,
            SpanEndUtc,
            HoldId(),
            holdRevision);
        EvidenceSelection? emphasis = SharedCounts.Read(SymbolName(), PeriodName())?.Selection;
        string display = $"{Shown}|{LatticeCount}|{ShowFibs}|{ShowChannels}|{ChannelDegree}|{ShowWaveLines}|{MinimumWavePixels}|{ShowChartReading}|{ShowReasoning}|{ShowInvalidation}|{ShowTargets}|{ShowContext}|{HoverEvidence}|{VisibleDegrees}|{Hold}|{Scenario}|{ClearAction}|{PriceFormat()}|{emphasis?.Kind}|{emphasis?.Name}|{emphasis?.ExpectedRatio}|{LabelPlate.ToArgb()}|{LabelText.ToArgb()}|{ScenarioId}|{FramePeriod}";
        bool analyzed = AnalysisSignature.Changed(analysisSignature, analysis) || pendingHold || pendingNext || pendingSave || pendingScenarioHold || pendingDelete;
        if (analyzed)
        {
            Rebuild();
            ApplyDegrees();
            analysisSignature = AnalysisSignature.Build(
                AtrLength,
                AtrMultiple,
                WindowBars,
                MaxSwingStep,
                AnchorDegree,
                Depth,
                Preset,
                WindowMode,
                SessionStart,
                SessionEnd,
                SessionTimeZone,
                tick,
                HistoricalData.Count,
                PinnedOriginUtc,
                ForcedPivotsUtc,
                Bias,
                HigherMultiple,
                Profile,
                StrictS1,
                StrictS2,
                StrictS3,
                StrictS4,
                StrictS5,
                DeepenSelectedWave ? DeepenOriginUtc : "",
                DeepenSelectedWave ? DeepenEndUtc : "",
                DeepenSelectedWave ? DeepenSlot.ToString() : "",
                DeepenSelectedWave ? DeepenFamily : "",
                LogScale,
                AnalystMode,
                AnalystMode ? AnalystFamily : "",
                AnalystMode ? AnalystPivotsUtc : "",
                SpanStartUtc,
                SpanEndUtc,
                HoldId(),
                holdRevision);
        }

        if (!analyzed)
            ApplyDegrees();

        display = $"{Shown}|{LatticeCount}|{ShowFibs}|{ShowChannels}|{ChannelDegree}|{ShowWaveLines}|{MinimumWavePixels}|{ShowChartReading}|{ShowReasoning}|{ShowInvalidation}|{ShowTargets}|{ShowContext}|{HoverEvidence}|{VisibleDegrees}|{ShowCountedDegrees}|{Hold}|{Scenario}|{ClearAction}|{PriceFormat()}|{emphasis?.Kind}|{emphasis?.Name}|{emphasis?.ExpectedRatio}|{LabelPlate.ToArgb()}|{LabelText.ToArgb()}|{ScenarioId}|{FramePeriod}";

        if (scene is null || analyzed || display != displaySignature)
        {
            cache.SelectScenario(ScenarioId);
            scene = cache.Scene(ShownChoice(), DisplayOptions(), NoAlternate, emphasis);
            displaySignature = display;
        }

        PublishFrame();
        string? frameNotice = FrameNotice();
        if (drawnBars.Count > 0)
            cache.RecordFrameOutside(drawnBars[^1].TimeUtc, frameNotice is not null && frameNotice.Contains(HigherFrame.Outside, StringComparison.Ordinal));
        ChangeLogText = cache.ChangeLogText;
        SharedCounts.Publish(SymbolName(), PeriodName(), cache.Counts, Shown, cache.LastAtr, PriceFormat(), cache.LastPrice, ShownChoice(), frameNotice, cache.Events);

        if (scene is null)
        {
            if (ShowChartReading)
                DrawStatus(args, "Elliott Wave: no scene.");
            return;
        }

        IChartWindow? window = PaintWindow(args);
        if (window?.CoordinatesConverter is null)
        {
            if (ShowChartReading)
                DrawStatus(args, "Elliott Wave: chart window is not ready.");
            return;
        }

        Graphics graphics = args.Graphics;
        var converter = window.CoordinatesConverter;
        RectangleF previousClip = graphics.ClipBounds;
        graphics.SetClip(window.ClientRectangle);
        try
        {
            IReadOnlyList<string> painted = DegreeStyle.PaintedDegrees(scene);
            string? highest = HighestPainted(painted);
            var paintedSegments = new List<ChartLine>();
            var hoverLines = new List<HoverLine>();
            var hoverLabels = new List<HoverLabel>();
            foreach (ChartLine line in scene.Lines)
            {
                if (line.Kind == StrokeKind.Target)
                {
                    DrawTarget(graphics, window, line);
                    hoverLines.Add(new HoverLine(
                        ChartX(converter, line.Bar1, line.Time1),
                        (float)converter.GetChartY(line.Price1),
                        ChartX(converter, line.Bar2, line.Time2),
                        (float)converter.GetChartY(line.Price2),
                        line.Degree,
                        line.Context,
                        line.Bar2 ?? -1,
                        line.Kind,
                        line.Label));
                    continue;
                }

                if (line.Kind == StrokeKind.Impulse)
                {
                    float x1 = ChartX(converter, line.Bar1, line.Time1);
                    float y1 = (float)converter.GetChartY(line.Price1);
                    float x2 = ChartX(converter, line.Bar2, line.Time2);
                    float y2 = (float)converter.GetChartY(line.Price2);
                    double length = Math.Sqrt(((x2 - x1) * (x2 - x1)) + ((y2 - y1) * (y2 - y1)));
                    bool top = highest is not null && string.Equals(line.Degree, highest, StringComparison.Ordinal);
                    if (!WaveDensity.PaintSegment(length, top, ShowWaveLines, MinimumWavePixels))
                        continue;
                    paintedSegments.Add(line);
                }

                Pen? pen = PenFor(line, painted);
                if (pen is null)
                    continue;

                if (line.Kind is StrokeKind.Impulse or StrokeKind.Channel)
                {
                    hoverLines.Add(new HoverLine(
                        ChartX(converter, line.Bar1, line.Time1),
                        (float)converter.GetChartY(line.Price1),
                        ChartX(converter, line.Bar2, line.Time2),
                        (float)converter.GetChartY(line.Price2),
                        line.Degree,
                        line.Context,
                        line.Bar2 ?? -1,
                        line.Kind,
                        line.Kind == StrokeKind.Channel ? HoverExplanation.StoredChannel(cache.Counts.Shown(ShownChoice()), line) : line.Label));
                }

                float width = pen.Width;
                if (line.Emphasized)
                    pen.Width = 3f;
                graphics.DrawLine(
                    pen,
                    ChartX(converter, line.Bar1, line.Time1),
                    (float)converter.GetChartY(line.Price1),
                    ChartX(converter, line.Bar2, line.Time2),
                    (float)converter.GetChartY(line.Price2));
                pen.Width = width;
                if (line.Kind is StrokeKind.Impulse or StrokeKind.Channel)
                    pen.Dispose();
            }

            DrawEvidenceLabels(graphics, converter, scene, painted);

            bool[]? labelKeep = ShowWaveLines ? WaveDensity.KeepLabels(scene.Labels, paintedSegments) : null;

            if (font is not null && labelBrush is not null)
            {
                bool labelsCapped = false;
                bool labelsHidden = false;
                using Brush plate = new SolidBrush(LabelPlate);
                foreach (IGrouping<(DateTime Time, double Price), ChartLabel> group in scene.Labels.GroupBy(label => (label.Time, label.Price)))
                {
                    float? previousAbove = null;
                    float? previousBelow = null;
                    foreach (ChartLabel label in group.OrderBy(label => label.Stack))
                    {
                        DegreePaint style = DegreeStyle.For(label.Degree, painted, FontSize, label.Context);
                        float pivotX = ChartX(converter, label.BarIndex >= 0 ? label.BarIndex : null, label.Time);
                        float pivotY = (float)converter.GetChartY(label.Price);
                        bool densityHidden = labelKeep is not null && !LabelKept(scene.Labels, labelKeep, label);
                        if (densityHidden)
                            labelsHidden = true;
                        if (label.Hollow && !densityHidden)
                        {
                            using Pen mark = new(Color.FromArgb(style.Alpha, style.Red, style.Green, style.Blue), 1.5f);
                            graphics.DrawEllipse(mark, pivotX - 3, pivotY - 3, 6, 6);
                        }

                        if (densityHidden)
                            continue;

                        if (label.Stack >= LabelLayout.MaxPaintedStack)
                        {
                            labelsCapped = true;
                            continue;
                        }

                        using Font labelFont = new("Segoe UI", style.LabelSize, FontStyle.Regular, GraphicsUnit.Pixel);
                        using Brush brush = new SolidBrush(LabelText);
                        SizeF size = graphics.MeasureString(label.Text, labelFont);
                        float previous = label.Above ? previousAbove ?? pivotY : previousBelow ?? pivotY;
                        (LabelBox text, LabelBox box) = LabelLayout.Place(pivotX, pivotY, label.Above, size.Width, size.Height, previous);
                        graphics.FillRectangle(plate, box.X, box.Y, box.Width, box.Height);
                        graphics.DrawString(label.Text, labelFont, brush, text.X, text.Y);
                        hoverLabels.Add(new HoverLabel(box.X, box.Y, box.Width, box.Height, label.Degree, label.Context, label.Stack, label.BarIndex, label.Text));
                        if (label.Above)
                            previousAbove = LabelLayout.OuterEdge(box, above: true);
                        else
                            previousBelow = LabelLayout.OuterEdge(box, above: false);
                    }
                }

                lastHoverLabels = hoverLabels;
                lastHoverLines = hoverLines;
                DrawHover(graphics, converter, window, hoverLabels, hoverLines);
                DrawPointerMarks(graphics, converter);

                if (ShowChartReading)
                {
                    Rectangle area = window.ClientRectangle;
                    float textY = area.Top + 8;
                    string status = ChartStatus();
                    if (labelsCapped)
                        status += "\nlabels capped";
                    if (labelsHidden)
                        status += "\nlabels hidden";
                    textY = DrawPlate(graphics, font, area, status, textY);
                    textY = DrawLegend(graphics, font, area, scene, painted, textY + 4);
                    IReadOnlyList<string> sentences = CountNarrative.SentencesFor(cache.Counts, Shown, ShownChoice(), PriceFormat());
                    if (sentences.Count == 4)
                    {
                        string reading = ShowReasoning
                            ? string.Join("\n", sentences)
                            : string.Join("\n", sentences[0], sentences[2], sentences[3]);
                        DrawPlate(graphics, font, area, reading, textY + 4);
                    }
                }
            }
        }
        finally
        {
            graphics.SetClip(previousClip);
        }
    }

    private string ChartStatus()
    {
        Pattern? count = cache.Counts.Shown(ShownChoice());
        if (count is null)
            return WithPointerFeedback(WithActionNotice(WithCorrection(WithFrameNotice(WithHoldNotice("Elliott Wave: " + EmptyStatus() + (LogScale ? ", Log" : ""))))));
        if (scene is null || (scene.Lines.Count == 0 && scene.Labels.Count == 0))
            return WithPointerFeedback(WithActionNotice(WithCorrection(WithFrameNotice(WithHoldNotice("Elliott Wave: " + EmptyStatus() + (LogScale ? ", Log" : ""))))));

        string fibs = ShowFibs ? "fibs on" : "fibs off";
        string channels = ShowChannels ? "channels on" : "channels off";
        string targets = $", targets {ShowTargets}";
        if (ShowTargets is TargetMode.Selected or TargetMode.Both)
        {
            bool drawn = scene is not null && scene.Lines.Any(line => line.Kind == StrokeKind.Target && !line.Cluster);
            if (!drawn)
                targets = $", no target zone, targets {ShowTargets}";
        }

        string scale = LogScale ? ", Log" : "";
        string consensus = CountPicker.ConsensusStatus(cache.Counts, count, cache.LastPrice, cache.LastAtr);
        string hold = HoldLabel.Name(cache.Counts) is string proposal ? proposal + ", " : "";
        string status = $"Elliott Wave: {hold}{count.Degree} {count.Family}, {fibs}, {channels}{targets}{consensus}{scale}";
        if (hold.StartsWith(HoldLabel.Complete, StringComparison.Ordinal))
            status += "\n" + CountNarrative.NextWaveSentence(count);
        if (!string.IsNullOrEmpty(cache.Counts.Notice))
            status += "\n" + cache.Counts.Notice;
        if (!string.IsNullOrEmpty(actionNotice))
            status += "\n" + actionNotice;
        return WithPointerFeedback(WithCorrection(WithFrameNotice(WithHoldNotice(status))));
    }

    private string WithPointerFeedback(string status)
    {
        bool conflict = string.Equals(actionNotice, "Choose one action.", StringComparison.Ordinal);
        string mode = PointerPrompt.Sentence(
            PointerName(Pointer),
            ParseAnalystPivots(AnalystPivotsUtc).Count,
            cache.SelectedHeldPivot is not null,
            conflict);
        if (!string.IsNullOrEmpty(mode))
            status += "\n" + mode;
        if (!string.IsNullOrEmpty(pointerNotice))
            status += "\n" + pointerNotice;
        return status;
    }

    private static string PointerName(PointerMode mode) => mode switch
    {
        PointerMode.PinOrigin => "Pin origin",
        PointerMode.ForcePivot => "Force pivot",
        PointerMode.DeepenWave => "Deepen wave",
        PointerMode.MarkAnalystPivot => "Mark analyst pivot",
        PointerMode.MovePivot => "Move held pivot",
        _ => "Off",
    };

    private string WithActionNotice(string status) =>
        string.IsNullOrEmpty(actionNotice) ? status : status + "\n" + actionNotice;

    private string WithCorrection(string status) =>
        string.IsNullOrEmpty(cache.CorrectionNotice) ? status : status + "\n" + cache.CorrectionNotice;

    private string WithHoldNotice(string status) =>
        string.IsNullOrEmpty(cache.HoldNotice) ? status : status + "\n" + cache.HoldNotice;

    private string WithFrameNotice(string status)
    {
        string? frame = FrameNotice();
        return string.IsNullOrEmpty(frame) ? status : status + "\n" + frame;
    }

    private string EmptyStatus()
    {
        if (ShownChoice() == "Alternate" && cache.Counts.Alternate is null)
            return NoAlternate;
        if (cache.Counts.Held is not null && cache.Counts.HeldPattern is null)
            return cache.HoldNotice.Contains("pivot bar is missing", StringComparison.Ordinal)
                ? "The pivot bar is missing."
                : "The held count could not be drawn.";
        if (!string.IsNullOrWhiteSpace(LatticeCount) && cache.Counts.Shown(ShownChoice()) is null)
            return "No lattice count matches Lattice count.";
        if (cache.Counts.Primary is null)
        {
            return string.IsNullOrEmpty(cache.Counts.Notice)
                ? "No valid count in this window."
                : cache.Counts.Notice;
        }

        return "The count is hidden by Visible degrees.";
    }

    private void DrawStatus(PaintChartEventArgs args, string text)
    {
        if (args?.Graphics is null || string.IsNullOrEmpty(text))
            return;

        try
        {
            int sizePx = Math.Clamp(FontSize, 8, 32);
            using Font statusFont = new("Segoe UI", sizePx, FontStyle.Bold, GraphicsUnit.Pixel);
            Rectangle area = args.Rectangle;
            if (area.Width <= 0 || area.Height <= 0)
                area = PaintWindow(args)?.ClientRectangle ?? new Rectangle(8, 8, 420, 28);

            SizeF size = args.Graphics.MeasureString(text, statusFont);
            float x = area.Right - size.Width - 12;
            float y = area.Top + 8;
            using Brush plate = new SolidBrush(LabelPlate);
            using Brush brush = new SolidBrush(LabelText);
            args.Graphics.FillRectangle(plate, x - 4, y - 2, size.Width + 8, size.Height + 4);
            args.Graphics.DrawString(text, statusFont, brush, x, y);
        }
        catch (Exception ex)
        {
            LogError(ex);
        }
    }

    private float DrawPlate(Graphics graphics, Font font, Rectangle area, string text, float y)
    {
        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        float width = 0;
        float height = 0;
        foreach (string line in lines)
        {
            SizeF size = graphics.MeasureString(line, font);
            width = Math.Max(width, size.Width);
            height += size.Height;
        }

        float x = area.Right - width - 12;
        using Brush plate = new SolidBrush(LabelPlate);
        using Brush brush = new SolidBrush(LabelText);
        graphics.FillRectangle(plate, x - 4, y - 2, width + 8, height + 4);
        foreach (string line in lines)
        {
            SizeF size = graphics.MeasureString(line, font);
            graphics.DrawString(line, font, brush, area.Right - size.Width - 12, y);
            y += size.Height;
        }

        return y;
    }

    private float DrawLegend(Graphics graphics, Font font, Rectangle area, ChartScene scene, IReadOnlyList<string> painted, float y)
    {
        var rows = new List<(Color Color, string Text)>();
        foreach (string degree in painted.OrderByDescending(degree => Array.IndexOf(Degree.SmallestToLargest, degree)))
        {
            DegreePaint style = DegreeStyle.For(degree, painted, FontSize, context: false);
            rows.Add((Color.FromArgb(style.Red, style.Green, style.Blue), degree));
        }

        if (ShowFibs)
            rows.Add((Color.Goldenrod, "fibs"));
        if (ShowChannels)
        {
            ChartLine? channelLine = scene.Lines.FirstOrDefault(line => line.Kind == StrokeKind.Channel);
            string sample = channelLine?.Degree
                ?? cache.Counts.Shown(ShownChoice())?.Degree
                ?? "Minute";
            DegreePaint channel = DegreeStyle.For(sample, painted, FontSize, context: false);
            rows.Add((Color.FromArgb(channel.Red, channel.Green, channel.Blue), "channels"));
        }
        if (ShowInvalidation)
            rows.Add((Color.OrangeRed, "invalidation"));
        if (ShowTargets != TargetMode.Off)
            rows.Add((Color.SeaGreen, "targets"));

        if (rows.Count == 0)
            return y;

        float width = 0;
        float height = 0;
        foreach ((Color _, string text) in rows)
        {
            SizeF size = graphics.MeasureString(text, font);
            width = Math.Max(width, size.Width + 16);
            height += size.Height;
        }

        float x = area.Right - width - 12;
        using Brush plate = new SolidBrush(LabelPlate);
        using Brush brush = new SolidBrush(LabelText);
        graphics.FillRectangle(plate, x - 4, y - 2, width + 8, height + 4);
        foreach ((Color color, string text) in rows)
        {
            SizeF size = graphics.MeasureString(text, font);
            using Brush swatch = new SolidBrush(color);
            graphics.FillRectangle(swatch, x, y + 3, 10, 10);
            graphics.DrawString(text, font, brush, x + 14, y);
            y += size.Height;
        }

        return y;
    }

    private static Graphics? GraphicsFromHdc(PaintChartEventArgs args)
    {
        object? hdc = args.GetType().GetProperty("Hdc")?.GetValue(args);
        if (hdc is IntPtr pointer && pointer != IntPtr.Zero)
            return Graphics.FromHdc(pointer);
        return null;
    }

    private IChartWindow? PaintWindow(PaintChartEventArgs args)
    {
        if (CurrentChart is null)
            return null;

        if (CurrentChart.MainWindow is not null)
            return CurrentChart.MainWindow;

        IChartWindow[]? windows = CurrentChart.Windows;
        if (windows is not null && args.WindowIndex >= 0 && args.WindowIndex < windows.Length)
            return windows[args.WindowIndex];

        return null;
    }

    private bool paintLogged;

    private void LogOnce(string message)
    {
        if (paintLogged)
            return;

        paintLogged = true;
        try
        {
            Core.Instance.Loggers.Log("[Elliott Wave] " + message, LoggingLevel.Error);
        }
        catch (Exception)
        {
        }
    }

    private static void LogError(Exception ex)
    {
        try
        {
            Core.Instance.Loggers.Log("[Elliott Wave] " + ex, LoggingLevel.Error);
        }
        catch (Exception)
        {
        }
    }

    private void ApplyPreset()
    {
        if (!presetReady)
        {
            appliedPreset = Preset;
            presetReady = true;
            return;
        }

        if (Preset != appliedPreset && Preset != ChartPreset.Custom)
        {
            AnchorDegree = ChartPresets.Anchor(Preset);
            Depth = ChartPresets.Depth(Preset);
            VisibleDegrees = ChartPresets.Visible(Preset);
            presetChanged = true;
        }
        else
        {
            Preset = ChartPresets.Resolve(Preset, AnchorDegree, Depth);
        }

        appliedPreset = Preset;
    }

    private void ApplyDegrees()
    {
        DegreeVisibility resolved = ChartPresets.ResolveVisibility(
            appliedDegreeText,
            appliedDegreeChecks,
            VisibleDegrees,
            ReadDegreeChecks(),
            ShowCountedDegrees,
            presetChanged,
            Preset,
            cache.Counts.Shown(ShownChoice()));
        WriteDegreeChecks(ChartPresets.Parse(resolved.Text));
        VisibleDegrees = resolved.Text;
        ShowCountedDegrees = resolved.FollowShown;
        appliedDegreeText = resolved.Text;
        appliedDegreeChecks = resolved.Text;
        presetChanged = false;
    }

    private Dictionary<string, bool> ReadDegreeChecks() => new(StringComparer.Ordinal)
    {
        ["Submicro"] = DegreeSubmicro,
        ["Micro"] = DegreeMicro,
        ["Subminuette"] = DegreeSubminuette,
        ["Minuette"] = DegreeMinuette,
        ["Minute"] = DegreeMinute,
        ["Minor"] = DegreeMinor,
        ["Intermediate"] = DegreeIntermediate,
        ["Primary"] = DegreePrimary,
        ["Cycle"] = DegreeCycle,
        ["Supercycle"] = DegreeSupercycle,
        ["Grand Supercycle"] = DegreeGrandSupercycle,
    };

    private void WriteDegreeChecks(HashSet<string> selected)
    {
        DegreeSubmicro = selected.Contains("Submicro");
        DegreeMicro = selected.Contains("Micro");
        DegreeSubminuette = selected.Contains("Subminuette");
        DegreeMinuette = selected.Contains("Minuette");
        DegreeMinute = selected.Contains("Minute");
        DegreeMinor = selected.Contains("Minor");
        DegreeIntermediate = selected.Contains("Intermediate");
        DegreePrimary = selected.Contains("Primary");
        DegreeCycle = selected.Contains("Cycle");
        DegreeSupercycle = selected.Contains("Supercycle");
        DegreeGrandSupercycle = selected.Contains("Grand Supercycle");
    }

    private string ShownChoice() =>
        string.IsNullOrWhiteSpace(LatticeCount) ? (Shown == CountSlot.Alternate ? "Alternate" : "Primary") : LatticeCount.Trim();

    private SceneOptions DisplayOptions() =>
        new(ShowFibs, ShowChannels, ShowReasoning, ShowInvalidation, ShowTargets: false, ChartPresets.Parse(VisibleDegrees), PriceFormat(), ShowContext, ChannelDegree, ShowTargets);

    private string PriceFormat()
    {
        double tick = Symbol != null && Symbol.TickSize > 0 ? Symbol.TickSize : 0.01;
        return PriceText.Format(tick);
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

        TimeOnly start = TimeOnly.TryParse(SessionStart, out TimeOnly parsedStart) ? parsedStart : new TimeOnly(9, 30);
        TimeOnly end = TimeOnly.TryParse(SessionEnd, out TimeOnly parsedEnd) ? parsedEnd : new TimeOnly(16, 0);
        IReadOnlyList<Bar> selected = SessionWindow.Select(bars, WindowMode, start, end, SessionTimeZone, out string? sessionNotice);
        drawnBars = selected;
        int window = WindowMode == WindowMode.Chart ? SessionWindow.ChartCap : WindowBars;
        double tickSize = Symbol != null && Symbol.TickSize > 0 ? Symbol.TickSize : 0.01;
        bool forming = SessionWindow.LastBarIsForming(bars, selected);
        cache.LoadHoldText(HoldText);
        cache.LoadScenarios(ScenarioText);
        cache.LoadChangeLog(ChangeLogText);
        cache.SelectScenario(ScenarioId);
        cache.OnBarClose(
            selected,
            new AnalysisRequest(
                AtrLength,
                AtrMultiple,
                window,
                MaxSwingStep,
                Depth,
                AnchorDegree,
                tickSize,
                forming,
                ParseTime(PinnedOriginUtc),
                ParseTimes(ForcedPivotsUtc),
                Bias,
                HigherBars(),
                Profile,
                StrictS1,
                StrictS2,
                StrictS3,
                StrictS4,
                StrictS5,
                DeepenSelectedWave ? ParseTime(DeepenOriginUtc) : null,
                DeepenSelectedWave ? ParseTime(DeepenEndUtc) : null,
                DeepenSlot,
                DeepenSelectedWave ? ParseFamily(DeepenFamily) : null,
                LogScale: LogScale,
                AnalystMode: AnalystMode,
                AnalystFamily: ParseFamily(AnalystFamily) ?? PatternFamily.Impulse,
                AnalystPivots: AnalystMode ? ParseAnalystPivots(AnalystPivotsUtc) : null,
                SpanStartUtc: ParseTime(SpanStartUtc),
                SpanEndUtc: ParseTime(SpanEndUtc)),
            SymbolName(),
            PeriodName());
        if (!string.IsNullOrEmpty(sessionNotice))
        {
            string combined = string.IsNullOrEmpty(cache.Counts.Notice) ? sessionNotice : cache.Counts.Notice + "\n" + sessionNotice;
            cache.ReplaceNotice(combined);
        }

        if (pendingHold)
        {
            pendingHold = false;
            DateTime holdTime = drawnBars.Count == 0 ? DateTime.UtcNow : drawnBars[^1].TimeUtc;
            if (cache.TryHoldShown(ShownChoice(), SymbolName(), PeriodName(), holdTime))
            {
                HoldText = cache.HoldText;
                ScenarioText = cache.ScenarioText;
                holdRevision = cache.HoldRevision;
            }
        }

        if (pendingNext)
        {
            pendingNext = false;
            DateTime holdTime = drawnBars.Count == 0 ? DateTime.UtcNow : drawnBars[^1].TimeUtc;
            if (cache.TryHoldNext(ShownChoice(), SymbolName(), PeriodName(), holdTime))
            {
                HoldText = cache.HoldText;
                ScenarioText = cache.ScenarioText;
                holdRevision = cache.HoldRevision;
            }
        }

        if (pendingSave)
        {
            pendingSave = false;
            DateTime savedAt = drawnBars.Count == 0 ? DateTime.UtcNow : drawnBars[^1].TimeUtc;
            cache.TrySaveScenario(ShownChoice(), SymbolName(), PeriodName(), savedAt);
            ScenarioText = cache.ScenarioText;
        }

        if (pendingScenarioHold)
        {
            pendingScenarioHold = false;
            DateTime holdTime = drawnBars.Count == 0 ? DateTime.UtcNow : drawnBars[^1].TimeUtc;
            if (cache.TryHoldScenario(ScenarioId, holdTime))
            {
                HoldText = cache.HoldText;
                holdRevision = cache.HoldRevision;
                ScenarioText = cache.ScenarioText;
            }
        }

        if (pendingDelete)
        {
            pendingDelete = false;
            cache.TryDeleteScenario(ScenarioId);
            ScenarioText = cache.ScenarioText;
        }

        if (cache.HoldEnded)
        {
            HoldText = "";
            ScenarioId = "";
            cache.SelectScenario("");
            holdRevision = cache.HoldRevision;
        }
        else if (cache.Counts.Held is not null)
        {
            HoldText = cache.HoldText;
        }

        ScenarioText = cache.ScenarioText;
        ChangeLogText = cache.ChangeLogText;

        if (AlertOnWaveComplete)
            Publish(cache.Pending);
    }

    private string HoldId() => HeldCount.TryParse(HoldText, out HeldCount? held) && held is not null ? held.Id : "";

    private float ChartX(IChartWindowCoordinatesConverter converter, int? barIndex, DateTime time)
    {
        if (barIndex is int index && index >= 0 && index < drawnBars.Count)
            time = drawnBars[index].TimeUtc;
        return (float)converter.GetChartX(time);
    }

    private void DrawTarget(Graphics graphics, IChartWindow window, ChartLine line)
    {
        if (targetPen is null || window.CoordinatesConverter is null || HistoricalData is null || HistoricalData.Count == 0)
            return;
        if (HistoricalData[HistoricalData.Count - 1, SeekOriginHistory.Begin] is not HistoryItemBar last)
            return;

        var converter = window.CoordinatesConverter;
        Rectangle area = window.ClientRectangle;
        float lastX = (float)converter.GetChartX(last.TimeLeft);
        float left;
        float right;
        if (line.Time2 != line.Time1)
        {
            left = (float)converter.GetChartX(line.Time1);
            right = (float)converter.GetChartX(line.Time2);
            if (right < left)
                (left, right) = (right, left);
        }
        else
        {
            left = Math.Max(lastX + 6, area.Left);
            right = area.Right - 4;
        }

        if (line.Time2 == line.Time1 && right - left < 8)
            return;
        if (right <= left)
            return;

        float y1 = (float)converter.GetChartY(line.Price1);
        float y2 = (float)converter.GetChartY(line.Price2);
        float top = Math.Min(y1, y2);
        float height = Math.Max(2f, Math.Abs(y2 - y1));
        if (line.Cluster)
        {
            if (clusterBrush is not null && Math.Abs(y2 - y1) >= 1f)
                graphics.FillRectangle(clusterBrush, left, top, right - left, height);
            if (clusterPen is not null)
            {
                graphics.DrawLine(clusterPen, left, y1, right, y1);
                if (Math.Abs(y2 - y1) >= 1f)
                    graphics.DrawLine(clusterPen, left, y2, right, y2);
            }
        }
        else
        {
            if (targetBrush is not null && Math.Abs(y2 - y1) >= 1f)
                graphics.FillRectangle(targetBrush, left, top, right - left, height);

            graphics.DrawLine(targetPen, left, y1, right, y1);
            if (Math.Abs(y2 - y1) >= 1f)
                graphics.DrawLine(targetPen, left, y2, right, y2);
        }

        if (font is null)
            return;

        double low = Math.Min(line.Price1, line.Price2);
        double high = Math.Max(line.Price1, line.Price2);
        string format = PriceFormat();
        string text = line.Time2 != line.Time1
            ? line.Label
            : low == high
                ? $"{line.Label} {low.ToString(format, CultureInfo.InvariantCulture)}"
                : $"{line.Label} {low.ToString(format, CultureInfo.InvariantCulture)} to {high.ToString(format, CultureInfo.InvariantCulture)}";
        DrawPlatedText(graphics, text, font, left + 4, top - drawnFontSize - 2);
    }

    private void DrawPlatedText(Graphics graphics, string text, Font textFont, float x, float y)
    {
        SizeF size = graphics.MeasureString(text, textFont);
        using Brush plate = new SolidBrush(LabelPlate);
        using Brush brush = new SolidBrush(LabelText);
        graphics.FillRectangle(plate, x - 2, y - 2, size.Width + 4, size.Height + 4);
        graphics.DrawString(text, textFont, brush, x, y);
    }

    private void DrawEvidenceLabels(Graphics graphics, IChartWindowCoordinatesConverter converter, ChartScene scene, IReadOnlyList<string> painted)
    {
        int lowest = painted.Count == 0
            ? Math.Clamp(FontSize, 8, 32)
            : painted.Min(degree => DegreeStyle.For(degree, painted, FontSize, context: false).LabelSize);
        int size = Math.Max(8, lowest - 2);
        using Font labelFont = new("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
        double close = LatestClose();

        var fibs = scene.Lines.Where(line => line.Kind == StrokeKind.Fibonacci).ToArray();
        if (fibs.Length > 0)
        {
            var boxes = new LabelBox[fibs.Length];
            var emphasized = new bool[fibs.Length];
            var distance = new double[fibs.Length];
            var order = new int[fibs.Length];
            for (int i = 0; i < fibs.Length; i++)
            {
                ChartLine line = fibs[i];
                SizeF text = graphics.MeasureString(line.Label, labelFont);
                float x = Math.Max(ChartX(converter, line.Bar1, line.Time1), ChartX(converter, line.Bar2, line.Time2));
                float y = (float)converter.GetChartY(line.Price1) - text.Height;
                boxes[i] = new LabelBox(x, y, text.Width, text.Height);
                emphasized[i] = line.Emphasized;
                distance[i] = double.IsFinite(close) ? Math.Abs(line.Price1 - close) : double.PositiveInfinity;
                order[i] = IndexOf(scene.Lines, line);
            }

            bool[] keep = FibLabelPick.Keep(boxes, emphasized, distance, order);
            for (int i = 0; i < fibs.Length; i++)
            {
                if (keep[i])
                    DrawPlatedText(graphics, fibs[i].Label, labelFont, boxes[i].X, boxes[i].Y);
            }
        }

        ChartLine? invalidation = scene.Lines.FirstOrDefault(line => line.Kind == StrokeKind.Invalidation);
        if (invalidation is not null && invalidationPen is not null)
        {
            string text = invalidation.Price1.ToString(PriceFormat(), CultureInfo.InvariantCulture);
            float x = Math.Max(ChartX(converter, invalidation.Bar1, invalidation.Time1), ChartX(converter, invalidation.Bar2, invalidation.Time2));
            float y = (float)converter.GetChartY(invalidation.Price1) - size;
            DrawPlatedText(graphics, text, labelFont, x, y);
        }
    }

    private static int IndexOf(IReadOnlyList<ChartLine> lines, ChartLine line)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (ReferenceEquals(lines[i], line))
                return i;
        }

        return int.MaxValue;
    }

    private double LatestClose()
    {
        if (HistoricalData is null || HistoricalData.Count == 0)
            return double.NaN;
        return HistoricalData[HistoricalData.Count - 1, SeekOriginHistory.Begin] is HistoryItemBar bar ? bar.Close : double.NaN;
    }

    private static string? HighestPainted(IReadOnlyList<string> painted)
    {
        string? highest = null;
        int rank = -1;
        foreach (string degree in painted)
        {
            int index = Array.IndexOf(Degree.SmallestToLargest, degree);
            if (index > rank)
            {
                rank = index;
                highest = degree;
            }
        }

        return highest;
    }

    private static bool LabelKept(IReadOnlyList<ChartLabel> labels, bool[] keep, ChartLabel label)
    {
        for (int i = 0; i < labels.Count; i++)
        {
            if (ReferenceEquals(labels[i], label))
                return keep[i];
        }

        return true;
    }

    private Pen? PenFor(ChartLine line, IReadOnlyList<string> painted)
    {
        if (line.Kind == StrokeKind.Impulse)
        {
            DegreePaint style = DegreeStyle.For(line.Degree, painted, FontSize, line.Context);
            return new Pen(Color.FromArgb(style.Alpha, style.Red, style.Green, style.Blue), style.Width);
        }

        if (line.Kind == StrokeKind.Channel)
        {
            DegreePaint style = DegreeStyle.For(line.Degree, painted, FontSize, context: false);
            return new Pen(Color.FromArgb(180, style.Red, style.Green, style.Blue), 1f) { DashStyle = DashStyle.Dash };
        }

        return line.Kind switch
        {
            StrokeKind.Fibonacci => fibPen,
            StrokeKind.Invalidation => invalidationPen,
            StrokeKind.Target => targetPen,
            _ => impulsePen,
        };
    }

    private void Publish(IReadOnlyList<AlertFlag> alerts)
    {
        foreach (AlertFlag alert in alerts)
            Core.Instance.Alert(alert.Message, SymbolName());
    }

    private string SymbolName() => Symbol?.Name ?? "";

    private string PeriodName() => HistoricalData?.Aggregation?.ToString() ?? "";

    private void PublishFrame()
    {
        if (!chartClaimed || !string.Equals(ChartId, claimedChartId, StringComparison.Ordinal))
        {
            if (chartClaimed)
                SharedCounts.ReleaseChartId(claimedChartId);
            ChartId = SharedCounts.ClaimChartId(ChartId);
            claimedChartId = ChartId;
            chartClaimed = true;
        }
        if (cache.Counts.Held is not HeldCount held || drawnBars.Count == 0)
        {
            SharedCounts.ClearFrame(claimedChartId);
            return;
        }

        SharedCounts.PublishFrame(new HeldFrame(
            claimedChartId,
            SymbolName(),
            PeriodName(),
            PeriodDuration(),
            cache.HoldRevision,
            drawnBars[^1].TimeUtc,
            held.Degree,
            held.Tree.Pivots,
            PivotEnds(held.Tree.Pivots)));
    }

    private string? FrameNotice()
    {
        if (string.IsNullOrWhiteSpace(FramePeriod))
            return null;
        HigherFrame.TryParse(FrameSnapshot, out HeldFrame? snapshot);
        HeldFrame? frame = HigherFrame.Current(SymbolName(), FramePeriod, snapshot);
        if (frame is not null)
        {
            string text = HigherFrame.Format(frame);
            if (!string.Equals(FrameSnapshot, text, StringComparison.Ordinal))
                FrameSnapshot = text;
        }
        else if (!string.IsNullOrEmpty(FrameSnapshot) && SharedCounts.Read(SymbolName(), FramePeriod) is not null)
            FrameSnapshot = "";

        return HigherFrame.Notice(cache.Counts.Held, drawnBars, FramePeriod, frame);
    }

    private DateTime[] PivotEnds(IReadOnlyList<HeldPivot> pivots)
    {
        TimeSpan duration = PeriodDuration();
        var ends = new DateTime[pivots.Count];
        for (int i = 0; i < pivots.Count; i++)
        {
            DateTime start = pivots[i].TimeUtc;
            DateTime end = duration > TimeSpan.Zero ? start + duration : start;
            for (int bar = 0; bar < drawnBars.Count; bar++)
            {
                if (drawnBars[bar].TimeUtc != start)
                    continue;
                if (bar + 1 < drawnBars.Count && drawnBars[bar + 1].TimeUtc > start)
                    end = drawnBars[bar + 1].TimeUtc;
                break;
            }

            ends[i] = end;
        }

        return ends;
    }

    private TimeSpan PeriodDuration()
    {
        if (HistoricalData?.Aggregation is HistoryAggregationTime current)
        {
            int multiplier = Math.Max(1, current.Period.PeriodMultiplier);
            if (current.Period.BasePeriod == BasePeriod.Month && drawnBars.Count > 0)
                return drawnBars[^1].TimeUtc.AddMonths(multiplier) - drawnBars[^1].TimeUtc;
            TimeSpan known = current.Period.BasePeriod switch
            {
                BasePeriod.Second => TimeSpan.FromSeconds(multiplier),
                BasePeriod.Minute => TimeSpan.FromMinutes(multiplier),
                BasePeriod.Hour => TimeSpan.FromHours(multiplier),
                BasePeriod.Day => TimeSpan.FromDays(multiplier),
                BasePeriod.Week => TimeSpan.FromDays(7 * multiplier),
                _ => TimeSpan.Zero,
            };
            if (known > TimeSpan.Zero)
                return known;
        }

        TimeSpan gap = TimeSpan.Zero;
        for (int i = 1; i < drawnBars.Count; i++)
        {
            TimeSpan step = drawnBars[i].TimeUtc - drawnBars[i - 1].TimeUtc;
            if (step > TimeSpan.Zero && (gap == TimeSpan.Zero || step < gap))
                gap = step;
        }

        return gap;
    }

    private void AdoptShiftedPointer(object? saved)
    {
        PointerMode? shifted = ReadPointer(saved);
        if (shifted is null)
            return;

        switch (shifted)
        {
            case PointerMode.HoldShown:
                Hold = HoldMenu.HoldShown;
                break;
            case PointerMode.ReleaseHold:
                Hold = HoldMenu.ReleaseHold;
                break;
            case PointerMode.HoldNext:
                Hold = HoldMenu.HoldNext;
                break;
            case PointerMode.SaveScenario:
                Scenario = ScenarioMenu.SaveScenario;
                break;
            case PointerMode.HoldScenario:
                Scenario = ScenarioMenu.HoldScenario;
                break;
            case PointerMode.DeleteScenario:
                Scenario = ScenarioMenu.DeleteScenario;
                break;
            case PointerMode.Unpin:
                ClearAction = ClearMenu.Unpin;
                break;
            case PointerMode.ClearForced:
                ClearAction = ClearMenu.ClearForced;
                break;
            case PointerMode.ClearAnalystPivots:
                ClearAction = ClearMenu.ClearAnalystPivots;
                break;
            default:
                return;
        }

        Pointer = PointerMode.Off;
    }

    private static PointerMode? ReadPointer(object? saved) => saved switch
    {
        PointerMode mode => mode,
        string text => ReadPointerName(text),
        int number when Enum.IsDefined(typeof(PointerMode), number) => (PointerMode)number,
        long number when number is >= int.MinValue and <= int.MaxValue && Enum.IsDefined(typeof(PointerMode), (int)number) => (PointerMode)(int)number,
        _ => null,
    };

    private static PointerMode? ReadPointerName(string text) => text switch
    {
        "Off" => PointerMode.Off,
        "Pin origin" => PointerMode.PinOrigin,
        "Unpin" => PointerMode.Unpin,
        "Force pivot" => PointerMode.ForcePivot,
        "Clear forced pivots" => PointerMode.ClearForced,
        "Deepen wave" => PointerMode.DeepenWave,
        "Mark analyst pivot" => PointerMode.MarkAnalystPivot,
        "Clear analyst pivots" => PointerMode.ClearAnalystPivots,
        "Hold shown count" => PointerMode.HoldShown,
        "Release hold" => PointerMode.ReleaseHold,
        "Hold next count" => PointerMode.HoldNext,
        "Save shown count as scenario" => PointerMode.SaveScenario,
        "Hold saved scenario" => PointerMode.HoldScenario,
        "Delete scenario" => PointerMode.DeleteScenario,
        "Move held pivot" => PointerMode.MovePivot,
        _ when Enum.TryParse(text, ignoreCase: false, out PointerMode parsed) => parsed,
        _ => null,
    };

    private void ApplyPointer()
    {
        menuActed = false;
        AdoptShiftedPointer(Pointer);
        if (Pointer != seenPointer && !pointerChangedByClick)
            pointerNotice = "";
        pointerChangedByClick = false;
        seenPointer = Pointer;
        int armed = (Pointer != PointerMode.Off ? 1 : 0)
            + (Hold != HoldMenu.Off ? 1 : 0)
            + (Scenario != ScenarioMenu.Off ? 1 : 0)
            + (ClearAction != ClearMenu.Off ? 1 : 0);
        if (armed > 1)
        {
            Pointer = PointerMode.Off;
            Hold = HoldMenu.Off;
            Scenario = ScenarioMenu.Off;
            ClearAction = ClearMenu.Off;
            if (movingPivot)
            {
                cache.CancelCorrection();
                movingPivot = false;
            }

            actionNotice = "Choose one action.";
            pointerNotice = "";
            menuActed = true;
            return;
        }

        if (armed == 1)
            actionNotice = "";

        if (Pointer == PointerMode.MovePivot)
            movingPivot = true;
        else if (movingPivot && Pointer == PointerMode.Off)
        {
            cache.CancelCorrection();
            movingPivot = false;
        }

        if (ClearAction == ClearMenu.ClearForced)
        {
            ForcedPivotsUtc = "";
            ClearAction = ClearMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (ClearAction == ClearMenu.Unpin)
        {
            PinnedOriginUtc = "";
            ClearAction = ClearMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (ClearAction == ClearMenu.ClearAnalystPivots)
        {
            AnalystPivotsUtc = "";
            ClearAction = ClearMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (Hold == HoldMenu.HoldShown)
        {
            pendingHold = true;
            Hold = HoldMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (Hold == HoldMenu.HoldNext)
        {
            pendingNext = true;
            Hold = HoldMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (Scenario == ScenarioMenu.SaveScenario)
        {
            pendingSave = true;
            Scenario = ScenarioMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (Scenario == ScenarioMenu.HoldScenario)
        {
            pendingScenarioHold = true;
            Scenario = ScenarioMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (Scenario == ScenarioMenu.DeleteScenario)
        {
            pendingDelete = true;
            Scenario = ScenarioMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
        else if (Hold == HoldMenu.ReleaseHold)
        {
            cache.ReleaseHold();
            HoldText = "";
            ScenarioId = "";
            cache.SelectScenario("");
            ScenarioText = cache.ScenarioText;
            ChangeLogText = cache.ChangeLogText;
            holdRevision = cache.HoldRevision;
            Hold = HoldMenu.Off;
            actionNotice = "";
            menuActed = true;
        }
    }

    private void ApplyPanelAction()
    {
        if (menuActed)
            return;

        PendingPanelAction? taken = SharedCounts.Take(SymbolName(), PeriodName());
        if (taken is null)
            return;

        if (!string.IsNullOrEmpty(taken.ScenarioId))
            ScenarioId = taken.ScenarioId;

        if (taken.Command == PanelCommands.HoldShown)
            pendingHold = true;
        else if (taken.Command == PanelCommands.SaveScenario)
            pendingSave = true;
        else if (taken.Command == PanelCommands.HoldScenario)
            pendingScenarioHold = true;
        else if (taken.Command == PanelCommands.ReleaseHold)
        {
            cache.ReleaseHold();
            HoldText = "";
            ScenarioId = "";
            cache.SelectScenario("");
            ScenarioText = cache.ScenarioText;
            ChangeLogText = cache.ChangeLogText;
            holdRevision = cache.HoldRevision;
        }
    }

    private void ApplyDeepen()
    {
        if (!DeepenSelectedWave)
        {
            DeepenOriginUtc = "";
            DeepenEndUtc = "";
            DeepenFamily = "";
            DeepenSlot = CountSlot.Primary;
            return;
        }

        if (!string.IsNullOrEmpty(DeepenOriginUtc) && !string.IsNullOrEmpty(DeepenEndUtc))
            return;
        if (cache.Counts.Shown(ShownChoice()) is not Pattern shown)
            return;

        DeepenSlot = Shown;
        DeepenFamily = shown.Family.ToString();
        DeepenOriginUtc = shown.Origin.TimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        DeepenEndUtc = shown.End.TimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
    }

    private void DrawPointerMarks(Graphics graphics, IChartWindowCoordinatesConverter converter)
    {
        double? deepenOriginPrice = PriceAt(DeepenOriginUtc);
        double? deepenEndPrice = PriceAt(DeepenEndUtc);
        HeldPivot? selected = null;
        if (cache.SelectedHeldPivot is DateTime selectedTime && cache.Counts.Held is HeldCount held)
            selected = HeldCountUpdater.AllPivots(held.Tree).FirstOrDefault(pivot => pivot.TimeUtc == selectedTime);

        var analyst = new List<PointerMark>();
        foreach (ManualPivot pivot in ParseAnalystPivots(AnalystPivotsUtc))
        {
            Bar? bar = drawnBars.FirstOrDefault(item => item.TimeUtc == pivot.TimeUtc);
            if (bar is Bar chosen)
                analyst.Add(new PointerMark("Analyst", chosen.TimeUtc, pivot.Kind == SwingKind.High ? chosen.High : chosen.Low));
        }

        IReadOnlyList<PointerMark> marks = PointerMarks.Build(
            PinnedOriginUtc,
            cache.Counts.Notice,
            cache.RunSwings,
            analyst,
            DeepenSelectedWave,
            ParseTime(DeepenOriginUtc),
            deepenOriginPrice,
            ParseTime(DeepenEndUtc),
            deepenEndPrice,
            selected?.TimeUtc,
            selected?.Price);

        int sizePx = Math.Clamp(FontSize, 8, 32);
        using Font markFont = new("Segoe UI", sizePx, FontStyle.Regular, GraphicsUnit.Pixel);
        foreach (PointerMark mark in marks)
        {
            float x = (float)converter.GetChartX(mark.TimeUtc);
            float y = (float)converter.GetChartY(mark.Price);
            DrawPlatedText(graphics, mark.Name, markFont, x + 4, y - sizePx - 2);
        }
    }

    private double? PriceAt(string text)
    {
        if (ParseTime(text) is not DateTime time)
            return null;
        foreach (Swing swing in cache.RunSwings)
        {
            if (swing.TimeUtc == time)
                return swing.Price;
        }

        Bar? bar = drawnBars.FirstOrDefault(item => item.TimeUtc == time);
        return bar is Bar chosen ? chosen.Close : null;
    }

    private void OnChartMouseMove(object? sender, ChartMouseNativeEventArgs args)
    {
        hoverActive = true;
        hoverX = args.Location.X;
        hoverY = args.Location.Y;
        OpenHoveredWave(lastHoverLabels, lastHoverLines);
        if (HoverEvidence)
            CurrentChart?.RedrawBuffer();
    }

    private void OnChartMouseLeave(object? sender, ChartMouseNativeEventArgs args)
    {
        hoverActive = false;
        CurrentChart?.RedrawBuffer();
    }

    private void OpenHoveredWave(IReadOnlyList<HoverLabel> labels, IReadOnlyList<HoverLine> lines)
    {
        if (!hoverActive)
            return;

        HoverHit? hit = HoverHitTest.Find(hoverX, hoverY, labels, lines);
        if (hit is not HoverHit found || found.Context)
            return;
        if (!found.Label && (found.Index < 0 || found.Index >= lines.Count || lines[found.Index].Kind != StrokeKind.Impulse))
            return;

        Pattern? shown = cache.Counts.Shown(ShownChoice());
        if (shown is null)
            return;

        int? wave = WaveTree.WaveAtBar(shown, found.BarIndex);
        if (wave is not int selected)
            return;

        EvidenceSelection next = WaveTree.Select(selected);
        EvidenceSelection? current = SharedCounts.Read(SymbolName(), PeriodName())?.Selection;
        if (current == next)
            return;

        SharedCounts.Select(SymbolName(), PeriodName(), next);
        CurrentChart?.RedrawBuffer();
    }

    private void DrawHover(
        Graphics graphics,
        IChartWindowCoordinatesConverter converter,
        IChartWindow window,
        IReadOnlyList<HoverLabel> labels,
        IReadOnlyList<HoverLine> lines)
    {
        if (!HoverEvidence || !hoverActive || scene is null)
            return;

        HoverHit? hit = HoverHitTest.Find(hoverX, hoverY, labels, lines);
        bool channelHit = hit is HoverHit found && !found.Label && found.Index >= 0 && found.Index < lines.Count && lines[found.Index].Kind == StrokeKind.Channel;
        IReadOnlyList<ChartLine> hover = ElliottWave.HoverEvidence.Select(cache.Counts.Shown(ShownChoice()), hit, channelHit, cache.LastAtr, cache.Bars);
        foreach (ChartLine line in hover)
        {
            if (line.Kind == StrokeKind.Target)
            {
                if (!cache.Counts.HoldNeedsReview && ShowTargets is TargetMode.Off or TargetMode.Clusters)
                    DrawTarget(graphics, window, line);
                continue;
            }

            if (fibPen is null || scene.Lines.Any(existing => existing.Kind == StrokeKind.Fibonacci && existing.Label == line.Label && existing.Degree == line.Degree))
                continue;

            graphics.DrawLine(
                fibPen,
                ChartX(converter, line.Bar1, line.Time1),
                (float)converter.GetChartY(line.Price1),
                ChartX(converter, line.Bar2, line.Time2),
                (float)converter.GetChartY(line.Price2));
            if (font is not null)
            {
                using Font labelFont = new("Segoe UI", Math.Max(8, FontSize - 2), FontStyle.Regular, GraphicsUnit.Pixel);
                float x = Math.Max(ChartX(converter, line.Bar1, line.Time1), ChartX(converter, line.Bar2, line.Time2));
                float y = (float)converter.GetChartY(line.Price1) - labelFont.Height;
                DrawPlatedText(graphics, line.Label, labelFont, x, y);
            }
        }

        string explanation = HoverExplanationText(hit, channelHit, labels, lines);
        if (font is not null && explanation.Length > 0)
            DrawHoverPlate(graphics, font, window.ClientRectangle, explanation, hoverX, hoverY);
    }

    private string HoverExplanationText(
        HoverHit? hit,
        bool channelHit,
        IReadOnlyList<HoverLabel> labels,
        IReadOnlyList<HoverLine> lines)
    {
        if (hit is not HoverHit found)
            return "";

        Pattern? shown = cache.Counts.Shown(ShownChoice());
        if (found.Context)
            return HoverExplanation.Text(HoverExplanationKind.Context, "", "", 0, 0, "", "", "");

        if (channelHit)
        {
            string channel = found.Index >= 0 && found.Index < lines.Count ? lines[found.Index].Name : "";
            return HoverExplanation.Text(HoverExplanationKind.Channel, "", "", 0, 0, channel, "", "");
        }

        if (!found.Label && found.Index >= 0 && found.Index < lines.Count && lines[found.Index].Kind == StrokeKind.Target)
            return lines[found.Index].Name;

        string waveLabel = WaveLabel(found, labels);
        FibEvidence? fib = ElliottWave.HoverEvidence.SelectedFib(shown, found, channelHit: false);
        string fibName = fib?.Name ?? "";
        double measured = fib?.ActualRatio ?? 0;
        double ideal = fib?.ExpectedRatio ?? 0;
        IReadOnlyList<string> sentences = CountNarrative.SentencesFor(cache.Counts, Shown, ShownChoice(), PriceFormat());
        string invalidation = sentences.Count == 4 ? sentences[2] : "";
        string next = sentences.Count == 4 ? sentences[3] : "";
        HoverExplanationKind kind = shown is not null && ElliottWave.HoverEvidence.IsDevelopingEnd(shown, found)
            ? HoverExplanationKind.DevelopingEnd
            : HoverExplanationKind.Wave;
        return HoverExplanation.Text(kind, waveLabel, fibName, measured, ideal, "", invalidation, next);
    }

    private string WaveLabel(HoverHit hit, IReadOnlyList<HoverLabel> labels)
    {
        if (hit.Label && hit.Index >= 0 && hit.Index < labels.Count && labels[hit.Index].Text.Length > 0)
            return labels[hit.Index].Text;

        if (scene is null)
            return "";

        ChartLabel? label = scene.Labels.FirstOrDefault(item =>
            item.BarIndex == hit.BarIndex
            && string.Equals(item.Degree, hit.Degree, StringComparison.Ordinal)
            && item.Context == hit.Context);
        return label?.Text ?? "";
    }

    private void DrawHoverPlate(Graphics graphics, Font font, Rectangle area, string text, float pointerX, float pointerY)
    {
        string[] rows = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        float width = 0;
        float height = 0;
        foreach (string row in rows)
        {
            SizeF size = graphics.MeasureString(row, font);
            width = Math.Max(width, size.Width);
            height += size.Height;
        }

        float x = pointerX + 12;
        float y = pointerY + 12;
        if (x + width + 8 > area.Right)
            x = pointerX - width - 16;
        if (y + height + 4 > area.Bottom)
            y = pointerY - height - 16;
        x = Math.Clamp(x, area.Left + 4, Math.Max(area.Left + 4, area.Right - width - 8));
        y = Math.Clamp(y, area.Top + 2, Math.Max(area.Top + 2, area.Bottom - height - 4));

        using Brush plate = new SolidBrush(LabelPlate);
        using Brush brush = new SolidBrush(LabelText);
        graphics.FillRectangle(plate, x - 4, y - 2, width + 8, height + 4);
        foreach (string row in rows)
        {
            graphics.DrawString(row, font, brush, x, y);
            y += graphics.MeasureString(row, font).Height;
        }
    }

    private void OnChartMouseDown(object? sender, ChartMouseNativeEventArgs args)
    {
        if (Pointer is not (PointerMode.PinOrigin or PointerMode.ForcePivot or PointerMode.DeepenWave or PointerMode.MarkAnalystPivot or PointerMode.MovePivot))
            return;
        if (args.Button != NativeMouseButtons.Left || CurrentChart?.MainWindow is null)
            return;
        if (!CurrentChart.MainWindow.ClientRectangle.Contains(args.Location))
            return;

        pointerNotice = "";
        pointerChangedByClick = true;
        DateTime time = CurrentChart.MainWindow.CoordinatesConverter.GetTime(args.Location.X);
        DateTime barTime = NearestBarTime(time);
        string text = barTime.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        if (Pointer == PointerMode.MovePivot)
        {
            if (cache.SelectedHeldPivot is null)
            {
                HeldPivot? nearest = cache.Counts.Held is HeldCount held
                    ? HeldCountUpdater.AllPivots(held.Tree).OrderBy(pivot => Math.Abs((pivot.TimeUtc - barTime).Ticks)).FirstOrDefault()
                    : null;
                if (nearest is not null)
                    cache.SelectHeldPivot(nearest.TimeUtc);
                else
                    pointerNotice = PointerPrompt.NoHeldCount;
            }
            else if (cache.SelectedHeldPivot is DateTime selected)
            {
                Bar? bar = drawnBars.FirstOrDefault(item => item.TimeUtc == barTime);
                if (bar is Bar chosen)
                {
                    double yPrice = CurrentChart.MainWindow.CoordinatesConverter.GetPrice(args.Location.Y);
                    SwingKind kind = Math.Abs(yPrice - chosen.High) <= Math.Abs(yPrice - chosen.Low) ? SwingKind.High : SwingKind.Low;
                    double price = kind == SwingKind.High ? chosen.High : chosen.Low;
                    cache.TryMoveHeldPivot(selected, barTime, kind, price);
                    HoldText = cache.HoldText;
                    ScenarioText = cache.ScenarioText;
                    ChangeLogText = cache.ChangeLogText;
                    holdRevision = cache.HoldRevision;
                    Pointer = PointerMode.Off;
                }
            }

            args.Handled = true;
            CurrentChart?.RedrawBuffer();
            return;
        }
        else if (Pointer == PointerMode.DeepenWave)
        {
            Pattern? wave = cache.Counts.Shown(ShownChoice()) is Pattern shown ? WaveAt(shown, barTime) : null;
            if (wave is not null)
            {
                DeepenSelectedWave = true;
                DeepenSlot = Shown;
                DeepenFamily = wave.Family.ToString();
                DeepenOriginUtc = wave.Origin.TimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
                DeepenEndUtc = wave.End.TimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
            }
            else
                pointerNotice = PointerPrompt.NoWave;
        }
        else if (Pointer == PointerMode.PinOrigin)
            PinnedOriginUtc = text;
        else if (Pointer == PointerMode.MarkAnalystPivot)
        {
            string mark = AnalystMark(barTime, args.Location.Y);
            AnalystPivotsUtc = string.IsNullOrEmpty(AnalystPivotsUtc) ? mark : AnalystPivotsUtc + "|" + mark;
            args.Handled = true;
            CurrentChart?.RedrawBuffer();
            return;
        }
        else
            ForcedPivotsUtc = string.IsNullOrEmpty(ForcedPivotsUtc) ? text : ForcedPivotsUtc + "|" + text;
        Pointer = PointerMode.Off;
        args.Handled = true;
        CurrentChart?.RedrawBuffer();
    }

    private static Pattern? WaveAt(Pattern pattern, DateTime barTime)
    {
        Pattern? best = null;
        Walk(pattern);
        return best;

        void Walk(Pattern current)
        {
            if (barTime < current.Origin.TimeUtc || barTime > current.End.TimeUtc)
                return;
            if (best is null
                || current.End.BarIndex - current.Origin.BarIndex < best.End.BarIndex - best.Origin.BarIndex)
                best = current;
            foreach (Pattern child in current.Children)
                Walk(child);
        }
    }

    private DateTime NearestBarTime(DateTime time)
    {
        DateTime nearest = time;
        long best = long.MaxValue;
        for (int i = 0; i < HistoricalData.Count; i++)
        {
            if (HistoricalData[i, SeekOriginHistory.Begin] is not HistoryItemBar item)
                continue;
            long gap = Math.Abs(item.TimeLeft.Ticks - time.Ticks);
            if (gap < best)
            {
                best = gap;
                nearest = item.TimeLeft;
            }
        }

        return nearest;
    }

    private IReadOnlyList<Bar>? HigherBars()
    {
        if (Bias == BiasMode.Off || Symbol == null || HistoricalData?.Aggregation is not HistoryAggregationTime current)
            return null;

        int multiplier = Math.Max(1, current.Period.PeriodMultiplier) * Math.Clamp(HigherMultiple, 2, 100);
        var period = new Period(current.Period.BasePeriod, multiplier);
        HistoricalData history = Symbol.GetHistory(period, HistoricalData.FromTime);
        var bars = new List<Bar>();
        for (int i = 0; i < history.Count; i++)
        {
            if (history[i, SeekOriginHistory.Begin] is not HistoryItemBar item)
                continue;
            bars.Add(new Bar(bars.Count, item.TimeLeft, item.Open, item.High, item.Low, item.Close, item.Volume));
        }

        return bars;
    }

    private static DateTime? ParseTime(string text) =>
        DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time)
            ? DateTime.SpecifyKind(time, DateTimeKind.Utc)
            : null;

    private static PatternFamily? ParseFamily(string text) =>
        Enum.TryParse(text, ignoreCase: false, out PatternFamily family) ? family : null;

    private static List<DateTime> ParseTimes(string text)
    {
        var times = new List<DateTime>();
        foreach (string part in text.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (ParseTime(part) is DateTime time)
                times.Add(time);
        }

        return times;
    }

    private string AnalystMark(DateTime barTime, int y)
    {
        double click = CurrentChart!.MainWindow!.CoordinatesConverter.GetPrice(y);
        double high = click;
        double low = click;
        for (int i = 0; i < HistoricalData.Count; i++)
        {
            if (HistoricalData[i, SeekOriginHistory.Begin] is not HistoryItemBar item)
                continue;
            if (item.TimeLeft != barTime)
                continue;
            high = item.High;
            low = item.Low;
            break;
        }

        string kind = Math.Abs(click - high) <= Math.Abs(click - low) ? "H" : "L";
        return barTime.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) + "|" + kind;
    }

    private static List<ManualPivot> ParseAnalystPivots(string text)
    {
        var pivots = new List<ManualPivot>();
        string[] parts = text.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i + 1 < parts.Length; i += 2)
        {
            if (ParseTime(parts[i]) is not DateTime time)
                continue;
            SwingKind kind = parts[i + 1] == "H" ? SwingKind.High : SwingKind.Low;
            pivots.Add(new ManualPivot(time, kind));
        }

        return pivots;
    }
}

public enum PointerMode
{
    Off,
    PinOrigin,
    Unpin,
    ForcePivot,
    ClearForced,
    DeepenWave,
    MarkAnalystPivot,
    ClearAnalystPivots,
    HoldShown,
    ReleaseHold,
    HoldNext,
    SaveScenario,
    HoldScenario,
    DeleteScenario,
    MovePivot,
}

public enum HoldMenu
{
    Off,
    HoldShown,
    ReleaseHold,
    HoldNext,
}

public enum ScenarioMenu
{
    Off,
    SaveScenario,
    HoldScenario,
    DeleteScenario,
}

public enum ClearMenu
{
    Off,
    Unpin,
    ClearForced,
    ClearAnalystPivots,
}
