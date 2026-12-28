namespace ElliottWave;

public sealed record SharedCount(
    string Symbol,
    string Period,
    CountSet Counts,
    CountSlot Slot,
    EvidenceSelection? Selection,
    long Version,
    double LastAtr = double.NaN,
    string PriceFormat = "0.########",
    double LastPrice = double.NaN,
    string? LatticeId = null,
    string? FrameNotice = null,
    IReadOnlyList<ChangeEvent>? ChangeLog = null);

/// <summary>
/// One result for one symbol and period, shared by the indicator and the panel in this process.
/// </summary>
public sealed record PendingPanelAction(string? ScenarioId, string? Command);

public static class PanelCommands
{
    public const string HoldShown = "Hold shown count";
    public const string ReleaseHold = "Release hold";
    public const string SaveScenario = "Save shown count as scenario";
    public const string HoldScenario = "Hold saved scenario";
}

public static class SharedCounts
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, SharedCount> slots = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, PendingPanelAction> pending = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, HeldFrame> frames = new(StringComparer.Ordinal);
    private static readonly HashSet<string> liveCharts = new(StringComparer.Ordinal);
    private static string? latestKey;

    public static string Key(string symbol, string period) => symbol + "|" + period;

    public static void Publish(string symbol, string period, CountSet counts, CountSlot slot, double lastAtr = double.NaN, string priceFormat = "0.########", double lastPrice = double.NaN, string? latticeId = null, string? frameNotice = null, IReadOnlyList<ChangeEvent>? changeLog = null)
    {
        ArgumentNullException.ThrowIfNull(counts);
        lock (Gate)
        {
            string key = Key(symbol, period);
            EvidenceSelection? selection = null;
            long version = 1;
            if (slots.TryGetValue(key, out SharedCount? existing))
            {
                selection = existing.Selection;
                if (ReferenceEquals(existing.Counts, counts) && existing.Slot == slot && existing.LastAtr == lastAtr && existing.PriceFormat == priceFormat && existing.LastPrice == lastPrice && existing.LatticeId == latticeId && existing.FrameNotice == frameNotice && SameLog(existing.ChangeLog, changeLog))
                    return;
                version = existing.Version + 1;
            }

            slots[key] = new SharedCount(symbol, period, counts, slot, selection, version, lastAtr, priceFormat, lastPrice, latticeId, frameNotice, changeLog?.ToArray());
            latestKey = key;
        }
    }

    public static SharedCount? Read(string symbol, string period)
    {
        lock (Gate)
            return Find(symbol, period);
    }

    public static IReadOnlyList<SharedCount> PublishedCounts()
    {
        lock (Gate)
        {
            return slots.Values
                .OrderBy(slot => slot.Symbol, StringComparer.Ordinal)
                .ThenBy(slot => slot.Period, StringComparer.Ordinal)
                .ToArray();
        }
    }

    public static IReadOnlyList<string> Published()
    {
        lock (Gate)
        {
            return slots.Values
                .Select(slot => slot.Symbol + " " + slot.Period)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToArray();
        }
    }

    public static string? Missing(string symbol, string period)
    {
        lock (Gate)
        {
            if (Find(symbol, period) is not null)
                return null;
            if (string.IsNullOrEmpty(symbol) && string.IsNullOrEmpty(period) && slots.Count > 1)
                return "Set the symbol and period. More than one chart is published.";
            if (slots.Count == 0)
                return "No count published.";
            return "No count for this symbol and period.";
        }
    }

    public static void Select(string symbol, string period, EvidenceSelection? selection)
    {
        lock (Gate)
        {
            SharedCount? existing = Find(symbol, period);
            if (existing is null)
                return;
            slots[Key(existing.Symbol, existing.Period)] = existing with { Selection = selection, Version = existing.Version + 1 };
        }
    }

    public static void Request(string symbol, string period, string command)
    {
        if (string.IsNullOrEmpty(command))
            return;
        lock (Gate)
        {
            SharedCount? existing = Find(symbol, period);
            if (existing is null)
                return;
            string key = Key(existing.Symbol, existing.Period);
            pending.TryGetValue(key, out PendingPanelAction? current);
            pending[key] = new PendingPanelAction(current?.ScenarioId, command);
        }
    }

    public static void ChooseScenario(string symbol, string period, string scenarioId)
    {
        if (string.IsNullOrEmpty(scenarioId))
            return;
        lock (Gate)
        {
            SharedCount? existing = Find(symbol, period);
            if (existing is null)
                return;
            string key = Key(existing.Symbol, existing.Period);
            pending.TryGetValue(key, out PendingPanelAction? current);
            pending[key] = new PendingPanelAction(scenarioId, current?.Command);
        }
    }

    public static PendingPanelAction? Take(string symbol, string period)
    {
        lock (Gate)
        {
            string key = Key(symbol, period);
            if (!pending.TryGetValue(key, out PendingPanelAction? action))
                return null;
            pending.Remove(key);
            return action;
        }
    }

    private static SharedCount? Find(string symbol, string period)
    {
        if (string.IsNullOrEmpty(symbol) && string.IsNullOrEmpty(period))
            return slots.Count == 1 && latestKey is not null ? slots[latestKey] : null;
        return slots.TryGetValue(Key(symbol, period), out SharedCount? shared) ? shared : null;
    }

    public static string ClaimChartId(string? chartId)
    {
        lock (Gate)
        {
            string id = string.IsNullOrWhiteSpace(chartId) ? Guid.NewGuid().ToString("N") : chartId;
            if (!liveCharts.Add(id))
                id = Guid.NewGuid().ToString("N");
            liveCharts.Add(id);
            return id;
        }
    }

    public static void ReleaseChartId(string? chartId)
    {
        if (string.IsNullOrEmpty(chartId))
            return;
        lock (Gate)
        {
            liveCharts.Remove(chartId);
            frames.Remove(chartId);
        }
    }

    public static void PublishFrame(HeldFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (string.IsNullOrEmpty(frame.ChartId) || frame.Pivots.Count == 0)
            return;
        lock (Gate)
            frames[frame.ChartId] = frame;
    }

    public static void ClearFrame(string chartId)
    {
        if (string.IsNullOrEmpty(chartId))
            return;
        lock (Gate)
            frames.Remove(chartId);
    }

    public static HeldFrame? ReadFrame(string symbol, string period)
    {
        if (string.IsNullOrEmpty(symbol) || string.IsNullOrEmpty(period))
            return null;
        lock (Gate)
        {
            HeldFrame? chosen = null;
            foreach (HeldFrame frame in frames.Values)
            {
                if (!string.Equals(frame.Symbol, symbol, StringComparison.Ordinal) || !string.Equals(frame.Period, period, StringComparison.Ordinal))
                    continue;
                if (chosen is null || frame.LastBarTimeUtc > chosen.LastBarTimeUtc || (frame.LastBarTimeUtc == chosen.LastBarTimeUtc && frame.HoldRevision >= chosen.HoldRevision))
                    chosen = frame;
            }

            return chosen;
        }
    }

    private static bool SameLog(IReadOnlyList<ChangeEvent>? left, IReadOnlyList<ChangeEvent>? right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left is null || right is null || left.Count != right.Count)
            return false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i] != right[i])
                return false;
        }

        return true;
    }

    public static void Clear()
    {
        lock (Gate)
        {
            slots.Clear();
            pending.Clear();
            frames.Clear();
            liveCharts.Clear();
            latestKey = null;
        }
    }
}

public static class CountShare
{
    public static Pattern? ForPanel(
        string symbol,
        string period,
        IReadOnlyList<Bar> bars,
        AnalysisRequest request,
        out int analyzeCalls)
    {
        // The panel is offered the same bars as the indicator. The shared slot is the result, so those bars are not analyzed.
        _ = bars;
        _ = request;
        analyzeCalls = 0;
        SharedCount? shared = SharedCounts.Read(symbol, period);
        if (shared is null)
            return null;
        return shared.Counts.Held is not null
            ? shared.Counts.HeldPattern
            : string.IsNullOrWhiteSpace(shared.LatticeId) ? shared.Counts.Choose(shared.Slot) : shared.Counts.Choose(shared.LatticeId);
    }
}
