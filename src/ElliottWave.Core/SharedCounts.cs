namespace ElliottWave;

public sealed record SharedCount(
    string Symbol,
    string Period,
    CountSet Counts,
    CountSlot Slot,
    EvidenceSelection? Selection,
    long Version);

/// <summary>
/// One result for one symbol and period, shared by the indicator and the panel in this process.
/// </summary>
public static class SharedCounts
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, SharedCount> slots = new(StringComparer.Ordinal);
    private static string? latestKey;

    public static string Key(string symbol, string period) => symbol + "|" + period;

    public static void Publish(string symbol, string period, CountSet counts, CountSlot slot)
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
                if (ReferenceEquals(existing.Counts, counts) && existing.Slot == slot)
                    return;
                version = existing.Version + 1;
            }

            slots[key] = new SharedCount(symbol, period, counts, slot, selection, version);
            latestKey = key;
        }
    }

    public static SharedCount? Read(string symbol, string period)
    {
        lock (Gate)
        {
            if (string.IsNullOrEmpty(symbol) && string.IsNullOrEmpty(period))
                return latestKey is null ? null : slots[latestKey];
            return slots.TryGetValue(Key(symbol, period), out SharedCount? shared) ? shared : null;
        }
    }

    public static void Select(string symbol, string period, EvidenceSelection? selection)
    {
        lock (Gate)
        {
            string key = string.IsNullOrEmpty(symbol) && string.IsNullOrEmpty(period)
                ? latestKey ?? ""
                : Key(symbol, period);
            if (!slots.TryGetValue(key, out SharedCount? existing))
                return;
            slots[key] = existing with { Selection = selection, Version = existing.Version + 1 };
        }
    }

    public static void Clear()
    {
        lock (Gate)
        {
            slots.Clear();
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
        return shared is null ? null : shared.Counts.Choose(shared.Slot);
    }
}
