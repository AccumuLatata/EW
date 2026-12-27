namespace ElliottWave;

public sealed record AlertFlag(string EventType, string Key, string Message);

/// <summary>
/// Holds the last count. A bar close or a settings change runs Analyze.
/// A tick writes the last price and evaluates invalidation without Analyze.
/// </summary>
public sealed class AnalysisCache
{
    private readonly HashSet<string> fired = new(StringComparer.Ordinal);
    private readonly HashSet<DateTime> developing = [];
    private readonly List<Swing> confirmed = [];
    private HeldCount? storedHold;
    private string chartSymbol = "";
    private string chartPeriod = "";

    public int AnalyzeCalls { get; private set; }

    public bool Dirty { get; private set; } = true;

    public double LastPrice { get; private set; } = double.NaN;

    public double DrawnInvalidation { get; private set; } = double.NaN;

    public CountSet Counts { get; private set; } = CountSet.Empty;

    public double LastAtr { get; private set; }

    public double LastTick { get; private set; } = 0.01;

    public IReadOnlyList<Bar> Bars { get; private set; } = [];

    public IReadOnlyList<Swing> ConfirmedPivots => confirmed;

    public IReadOnlyList<AlertFlag> Pending { get; private set; } = [];

    public int HoldRevision { get; private set; }

    public string HoldNotice { get; private set; } = "";

    public string HoldText => storedHold?.ToText() ?? "";

    public string HoldId => storedHold?.Id ?? "";

    public void ReplaceNotice(string notice) => Counts = Counts with { Notice = notice };

    public void LoadHoldText(string? text)
    {
        storedHold = HeldCount.TryParse(text, out HeldCount? held) ? held : null;
    }

    public bool TryHoldShown(string? choice, string symbol, string period, DateTime holdTimeUtc)
    {
        Pattern? shown = Counts.Shown(choice);
        HeldCount? held = HoldAction.TryHold(shown, symbol, period, holdTimeUtc, out string notice);
        if (held is null)
        {
            HoldNotice = notice;
            return false;
        }

        storedHold = held;
        HoldNotice = "";
        HoldRevision++;
        ApplyHold();
        return true;
    }

    public void ReleaseHold()
    {
        if (storedHold is null && Counts.Held is null)
            return;

        storedHold = null;
        HoldNotice = "";
        HoldRevision++;
        Counts = Counts with { Held = null, HeldPattern = null };
        DrawnInvalidation = Counts.Primary is null ? double.NaN : Counts.Primary.InvalidationPrice;
    }

    public ChartScene Scene(CountSlot slot, SceneOptions options, string? emptyReason = null, EvidenceSelection? emphasis = null) =>
        Scene(slot == CountSlot.Alternate ? "Alternate" : "Primary", options, emptyReason, emphasis);

    public ChartScene Scene(string choice, SceneOptions options, string? emptyReason = null, EvidenceSelection? emphasis = null)
    {
        Pattern? count = Counts.Shown(choice);
        CountSlot slot = Counts.SlotOf(choice);
        string? empty = choice == "Alternate" && count is null && Counts.Held is null
            ? emptyReason ?? "No diverse alternate in this window."
            : null;
        bool primary = Counts.Held is null && (choice is "Primary" or "Preferred" || string.IsNullOrWhiteSpace(choice));
        Pattern? context = primary ? Counts.Context : null;
        CountSet? sceneCounts = primary ? Counts : Counts with { Context = null, ContextChain = null };
        return SceneBuilder.Build(count, options, empty, Counts.Notice, emphasis, context, LastAtr, sceneCounts, slot, Bars, LastTick, choice);
    }

    public void OnTick(double price, string symbol, string period)
    {
        LastPrice = price;
        var alerts = new List<AlertFlag>();
        Pattern? shown = Counts.Held is not null ? Counts.HeldPattern : Counts.Primary;
        if (shown is not null && LiveRules.Touched(shown, price))
        {
            string id = shown.InvalidationPrice.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);
            AlertFlag? alert = Raise("InvalidationTouched", symbol, period, id, $"Invalidation touched at {id}");
            if (alert is not null)
                alerts.Add(alert);
        }

        Pending = alerts;
    }

    public void OnBarClose(IReadOnlyList<Bar> bars, AnalysisRequest request, string symbol, string period)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(request);

        chartSymbol = symbol;
        chartPeriod = period;
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        AnalyzeCalls++;
        Dirty = false;
        Counts = run.Counts;
        LastAtr = run.LastAtr;
        LastTick = request.TickSize;
        Bars = bars;
        LastPrice = bars.Count == 0 ? LastPrice : bars[^1].Close;
        DrawnInvalidation = run.Counts.Primary is null ? double.NaN : run.Counts.Primary.InvalidationPrice;
        ApplyHold();

        confirmed.Clear();
        var nowDeveloping = new HashSet<DateTime>();
        foreach (Swing swing in run.Swings)
        {
            if (swing.IsDeveloping)
                nowDeveloping.Add(swing.TimeUtc);
            else
                confirmed.Add(swing);
        }

        var alerts = new List<AlertFlag>();
        foreach (DateTime time in developing)
        {
            if (!confirmed.Any(swing => swing.TimeUtc == time))
                continue;

            string id = time.ToString("o");
            AlertFlag? alert = Raise("WaveCompleted", symbol, period, id, $"Wave complete at {id}");
            if (alert is not null)
                alerts.Add(alert);
        }

        developing.Clear();
        foreach (DateTime time in nowDeveloping)
            developing.Add(time);

        Pending = alerts;
    }

    private void ApplyHold()
    {
        if (storedHold is null || !SameChart(storedHold))
        {
            if (storedHold is not null && !SameChart(storedHold))
                storedHold = null;
            if (Counts.Held is not null)
                Counts = Counts with { Held = null, HeldPattern = null };
            return;
        }

        HeldCount updated = HeldCountUpdater.Update(storedHold, Bars);
        storedHold = updated;
        Pattern? restored = HeldPattern.Restore(updated, Bars, LastTick, LastAtr);
        Counts = Counts with { Held = updated, HeldPattern = restored };
        DrawnInvalidation = restored is null ? double.NaN : restored.InvalidationPrice;
    }

    private bool SameChart(HeldCount held) =>
        (held.Symbol.Length == 0 || chartSymbol.Length == 0 || string.Equals(held.Symbol, chartSymbol, StringComparison.Ordinal))
        && (held.Period.Length == 0 || chartPeriod.Length == 0 || string.Equals(held.Period, chartPeriod, StringComparison.Ordinal));

    private AlertFlag? Raise(string eventType, string symbol, string period, string id, string message)
    {
        string key = $"{symbol}|{period}|{eventType}|{id}";
        if (!fired.Add(key))
            return null;

        return new AlertFlag(eventType, key, message);
    }
}
