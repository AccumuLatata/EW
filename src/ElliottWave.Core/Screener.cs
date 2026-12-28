using System.Globalization;

namespace ElliottWave;

public sealed record ScreenerRow(
    string Symbol,
    string Period,
    string Degree,
    string Trend,
    string CurrentWave,
    string Agreement,
    double Target,
    double Exit,
    double RewardRisk,
    bool Published,
    string State = "");

/// <summary>
/// Ranks published charts from stored DAY-28 summary fields. It does not analyze.
/// </summary>
public static class Screener
{
    public static IReadOnlyList<ScreenerRow> Rows(string sort = "RewardRisk")
    {
        ScreenerRow[] rows = SharedCounts.PublishedCounts().Select(FromPublished).ToArray();
        return Sort(rows, sort);
    }

    public static ScreenerRow Empty(string symbol, string period) =>
        new(symbol, period, "", "", "", "", double.NaN, double.NaN, double.NaN, false);

    public static IReadOnlyList<ScreenerRow> Sort(IReadOnlyList<ScreenerRow> rows, string sort)
    {
        IOrderedEnumerable<ScreenerRow> ordered = sort switch
        {
            "Trend" => rows.OrderBy(row => row.Trend, StringComparer.Ordinal),
            "Degree" => rows.OrderBy(row => row.Degree, StringComparer.Ordinal),
            "Symbol" => rows.OrderBy(row => row.Symbol, StringComparer.Ordinal).ThenBy(row => row.Period, StringComparer.Ordinal),
            _ => rows.OrderByDescending(row => double.IsFinite(row.RewardRisk) ? row.RewardRisk : double.NegativeInfinity),
        };
        return ordered.ThenBy(row => row.Symbol, StringComparer.Ordinal).ThenBy(row => row.Period, StringComparer.Ordinal).ToArray();
    }

    public static string Format(ScreenerRow row, string? priceFormat = null)
    {
        if (!row.Published)
            return row.Symbol + " " + row.Period;
        string format = string.IsNullOrWhiteSpace(priceFormat) ? "0.########" : priceFormat;
        string target = double.IsFinite(row.Target) ? row.Target.ToString(format, CultureInfo.InvariantCulture) : "none";
        string exit = double.IsFinite(row.Exit) ? row.Exit.ToString(format, CultureInfo.InvariantCulture) : "none";
        string reward = double.IsFinite(row.RewardRisk) ? row.RewardRisk.ToString("0.##", CultureInfo.InvariantCulture) : "none";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{row.Symbol} {row.Period} {row.State} {row.Degree} {row.CurrentWave} {row.Agreement} {row.Trend} target {target} exit {exit} R/R {reward}");
    }

    private static ScreenerRow FromPublished(SharedCount shared)
    {
        IReadOnlyList<DegreeSummaryRow> summary = DegreeSummary.Rows(shared.Counts, shared.LastPrice, shared.LastAtr);
        string choice = string.IsNullOrWhiteSpace(shared.LatticeId)
            ? (shared.Slot == CountSlot.Alternate ? "Alternate" : "Primary")
            : shared.LatticeId;
        Pattern? shown = shared.Counts.Shown(choice);
        string? degree = shared.Counts.Held?.Degree ?? shown?.Degree;
        DegreeSummaryRow? row = degree is null
            ? summary.FirstOrDefault()
            : summary.FirstOrDefault(item => item.Degree == degree)
                ?? (shared.Counts.Held is null ? summary.FirstOrDefault() : null);
        if (row is null)
            return Empty(shared.Symbol, shared.Period) with { Published = true };

        return new ScreenerRow(
            shared.Symbol,
            shared.Period,
            row.Degree,
            row.Trend,
            row.CurrentWave,
            row.Agree.ToString(CultureInfo.InvariantCulture) + "/" + row.DegreeCount.ToString(CultureInfo.InvariantCulture),
            row.NearTarget,
            row.Exit,
            row.RewardRisk,
            true,
            row.State);
    }

    public static string PriceFormat(string symbol, string period) =>
        SharedCounts.Read(symbol, period)?.PriceFormat ?? "0.########";
}
