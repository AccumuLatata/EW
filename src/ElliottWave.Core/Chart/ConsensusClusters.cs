using System.Globalization;

namespace ElliottWave;

/// <summary>
/// One stored visit cluster. Prices and times come from lattice targets and windows.
/// </summary>
public sealed record VisitCluster(
    ImpliedTrend Direction,
    double PriceLow,
    double PriceHigh,
    double Midpoint,
    DateTime TimeStart,
    DateTime TimeEnd,
    int StartBar,
    int EndBar,
    IReadOnlyList<double> StoredPrices,
    string Label);

/// <summary>
/// DAY-29 consensus clusters from stored lattice targets and stored visit windows.
/// </summary>
public static class ConsensusClusters
{
    public const int TimeClusterBars = 2;

    public static double Tolerance(double tickSize, double latestAtr) =>
        Math.Max(2 * (tickSize > 0 ? tickSize : 0.01), latestAtr > 0 ? 0.1 * latestAtr : 0);

    public static IReadOnlyList<VisitCluster> Build(
        CountSet counts,
        double latestAtr,
        double tickSize,
        IReadOnlyList<Bar>? bars)
    {
        ArgumentNullException.ThrowIfNull(counts);
        if (counts.Scenarios is { Count: > 0 })
            return FromScenarios(counts, latestAtr, tickSize, bars);

        var clusters = new List<VisitCluster>();
        foreach (ImpliedTrend direction in new[] { ImpliedTrend.Up, ImpliedTrend.Down })
        {
            MemberTarget[] members = counts.Members
                .Where(member => member.Trend == direction)
                .Select(member => TargetOf(member, latestAtr, bars))
                .Where(target => target is not null)
                .Cast<MemberTarget>()
                .ToArray();
            if (members.Length == 0)
                continue;

            List<MemberTarget[]> priceClusters = ClusterPrices(members, Tolerance(tickSize, latestAtr));
            List<MemberTarget[]> timeClusters = ClusterTimes(members);
            foreach (MemberTarget[] price in priceClusters)
            {
                foreach (MemberTarget[] time in timeClusters)
                {
                    MemberTarget[] overlap = price.Where(item => time.Any(other => other.Id == item.Id)).ToArray();
                    if (overlap.Length == 0)
                        continue;
                    clusters.Add(Visit(direction, overlap, bars));
                }
            }
        }

        return clusters;
    }

    private static IReadOnlyList<VisitCluster> FromScenarios(
        CountSet counts,
        double latestAtr,
        double tickSize,
        IReadOnlyList<Bar>? bars)
    {
        var restored = new List<(string Id, Pattern Count, ImpliedTrend Trend)>();
        foreach (Scenario scenario in counts.Scenarios ?? [])
        {
            if (scenario.Invalidated)
                continue;
            HeldCount record = scenario.Held && counts.Held is not null ? counts.Held : scenario.Count;
            Pattern? pattern = HeldPattern.Restore(record, bars ?? [], tickSize, latestAtr);
            if (pattern is null || SceneBuilder.Targets(pattern, latestAtr, bars).Count == 0)
                continue;
            restored.Add((scenario.Id, pattern, CountNarrative.NextWaveDirection(pattern)));
        }

        if (restored.Count < 2)
            return [];

        var clusters = new List<VisitCluster>();
        foreach (ImpliedTrend direction in new[] { ImpliedTrend.Up, ImpliedTrend.Down })
        {
            MemberTarget[] members = restored
                .Where(item => item.Trend == direction)
                .Select(item => TargetOf(new LatticeMember(item.Id, item.Count.Family, item.Count.Degree, 0, 0, item.Count.InvalidationPrice, "", item.Trend, item.Count), latestAtr, bars))
                .Where(target => target is not null)
                .Cast<MemberTarget>()
                .ToArray();
            if (members.Length < 2)
                continue;

            List<MemberTarget[]> priceClusters = ClusterPrices(members, Tolerance(tickSize, latestAtr));
            List<MemberTarget[]> timeClusters = ClusterTimes(members);
            foreach (MemberTarget[] price in priceClusters)
            {
                foreach (MemberTarget[] time in timeClusters)
                {
                    MemberTarget[] overlap = price.Where(item => time.Any(other => other.Id == item.Id)).ToArray();
                    if (overlap.Length < 2)
                        continue;
                    VisitCluster cluster = Visit(direction, overlap, bars);
                    clusters.Add(cluster with { Label = cluster.Label.Replace("Cluster ", "Cluster saved scenarios ", StringComparison.Ordinal) });
                }
            }
        }

        return clusters;
    }

    public static IReadOnlyList<ChartLine> Lines(IReadOnlyList<VisitCluster> clusters) =>
        clusters.Select(cluster => new ChartLine(
            StrokeKind.Target,
            cluster.TimeStart,
            cluster.PriceLow,
            cluster.TimeEnd,
            cluster.PriceHigh,
            cluster.Label,
            Bar1: cluster.StartBar,
            Bar2: cluster.EndBar,
            Cluster: true)).ToArray();

    private static MemberTarget? TargetOf(LatticeMember member, double latestAtr, IReadOnlyList<Bar>? bars)
    {
        IReadOnlyList<ChartLine> targets = SceneBuilder.Targets(member.Count, latestAtr, bars);
        if (targets.Count == 0)
            return null;

        ChartLine zone = targets[0];
        double low = Math.Min(zone.Price1, zone.Price2);
        double high = Math.Max(zone.Price1, zone.Price2);
        double[] prices = low == high ? [low] : [low, high];
        double representative = Math.Abs(low - member.Count.End.Price) <= Math.Abs(high - member.Count.End.Price) ? low : high;
        bool timed = VisitWindow.TryProject(member.Count, bars, out DateTime start, out DateTime end, out int barsLong);
        int startBar = VisitWindow.StartBar(member.Count);
        return new MemberTarget(
            member.Id,
            prices,
            representative,
            timed,
            timed ? startBar : member.Count.End.BarIndex,
            timed ? startBar + barsLong : member.Count.End.BarIndex,
            timed ? barsLong : 0,
            timed ? start : member.Count.End.TimeUtc,
            timed ? end : member.Count.End.TimeUtc);
    }

    private static List<MemberTarget[]> ClusterPrices(MemberTarget[] members, double tolerance)
    {
        MemberTarget[] ordered = members.OrderBy(member => member.Representative).ThenBy(member => member.Id, StringComparer.Ordinal).ToArray();
        var clusters = new List<List<MemberTarget>>();
        foreach (MemberTarget member in ordered)
        {
            JoinAll(clusters, member, other => Math.Abs(other.Representative - member.Representative) <= tolerance);
        }

        return clusters.Select(cluster => cluster.ToArray()).ToList();
    }

    private static List<MemberTarget[]> ClusterTimes(MemberTarget[] members)
    {
        MemberTarget[] timed = members.Where(member => member.Timed).ToArray();
        var clusters = new List<List<MemberTarget>>();
        if (timed.Length > 0)
        {
            double median = Median(timed.Select(member => (double)member.WindowBars).OrderBy(value => value).ToArray());
            double startTolerance = Math.Max(TimeClusterBars, 0.1 * median);
            foreach (MemberTarget member in timed.OrderBy(item => item.StartBar).ThenBy(item => item.Id, StringComparer.Ordinal))
            {
                JoinAll(clusters, member, other => WindowsMerge(other, member, startTolerance));
            }
        }

        MemberTarget[] untimed = members.Where(item => !item.Timed).ToArray();
        if (untimed.Length > 0)
            clusters.Add(untimed.ToList());

        return clusters.Select(cluster => cluster.ToArray()).ToList();
    }

    private static void JoinAll(List<List<MemberTarget>> clusters, MemberTarget member, Func<MemberTarget, bool> merges)
    {
        List<MemberTarget>? home = clusters.FirstOrDefault(cluster => cluster.All(merges));
        if (home is null)
            clusters.Add([member]);
        else
            home.Add(member);
    }

    private static bool WindowsMerge(MemberTarget left, MemberTarget right, double startTolerance)
    {
        bool overlap = left.StartBar <= right.EndBar && right.StartBar <= left.EndBar;
        bool startsClose = Math.Abs(left.StartBar - right.StartBar) <= startTolerance;
        return overlap || startsClose;
    }

    private static VisitCluster Visit(ImpliedTrend direction, MemberTarget[] members, IReadOnlyList<Bar>? bars)
    {
        double[] stored = members.SelectMany(member => member.Prices).Distinct().OrderBy(price => price).ToArray();
        double low = stored[0];
        double high = stored[^1];
        double midpoint = stored.Average();
        bool timed = members.All(member => member.Timed);
        DateTime start;
        DateTime end;
        int startBar;
        int endBar;
        if (timed)
        {
            startBar = members.Max(member => member.StartBar);
            endBar = members.Min(member => member.EndBar);
            if (endBar < startBar)
            {
                startBar = members.Min(member => member.StartBar);
                endBar = members.Max(member => member.EndBar);
            }

            start = members.Select(member => member.TimeStart).Max();
            end = members.Select(member => member.TimeEnd).Min();
            if (end < start)
            {
                start = members.Select(member => member.TimeStart).Min();
                end = members.Select(member => member.TimeEnd).Max();
            }
        }
        else
        {
            startBar = members.Max(member => member.StartBar);
            endBar = startBar;
            DateTime edge = bars is { Count: > 0 } ? bars[^1].TimeUtc : members[0].TimeStart;
            start = edge;
            end = edge;
        }

        string prices = low == high
            ? low.ToString("0.########", CultureInfo.InvariantCulture)
            : $"{low.ToString("0.########", CultureInfo.InvariantCulture)} to {high.ToString("0.########", CultureInfo.InvariantCulture)}";
        string label = timed
            ? $"Cluster {direction} {prices} {start:yyyy-MM-dd HH:mm} to {end:yyyy-MM-dd HH:mm}"
            : $"Cluster {direction} {prices}";
        return new VisitCluster(direction, low, high, midpoint, start, end, startBar, endBar, stored, label);
    }

    private static double Median(double[] sorted)
    {
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    private sealed record MemberTarget(
        string Id,
        double[] Prices,
        double Representative,
        bool Timed,
        int StartBar,
        int EndBar,
        int WindowBars,
        DateTime TimeStart,
        DateTime TimeEnd);
}
