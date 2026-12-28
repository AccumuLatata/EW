using System.Globalization;

namespace ElliottWave;

/// <summary>
/// Formats one consensus row per assembled lattice degree. It does not rescore.
/// </summary>
public sealed record DegreeSummaryRow(
    string Degree,
    string CurrentWave,
    int Agree,
    int DegreeCount,
    string Trend,
    double NearTarget,
    double Exit,
    double RewardRisk,
    string State = "Proposal");

public static class DegreeSummary
{
    public static IReadOnlyList<DegreeSummaryRow> Rows(CountSet counts, double lastPrice, double latestAtr)
    {
        ArgumentNullException.ThrowIfNull(counts);
        List<DegreeSummaryRow> rows = counts.Members
            .GroupBy(member => member.Degree, StringComparer.Ordinal)
            .OrderBy(group => DegreeIndex(group.Key))
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => Row(counts, group.Key, group.ToArray(), lastPrice, latestAtr))
            .ToList();
        if (counts.Held is not null && rows.All(row => !string.Equals(row.Degree, counts.Held.Degree, StringComparison.Ordinal)))
        {
            rows.Add(Row(counts, counts.Held.Degree, [], lastPrice, latestAtr));
            rows.Sort((left, right) =>
            {
                int order = DegreeIndex(left.Degree).CompareTo(DegreeIndex(right.Degree));
                return order != 0 ? order : string.Compare(left.Degree, right.Degree, StringComparison.Ordinal);
            });
        }

        return rows;
    }

    public static string Format(DegreeSummaryRow row, string priceFormat)
    {
        string format = string.IsNullOrWhiteSpace(priceFormat) ? "0.########" : priceFormat;
        string target = double.IsFinite(row.NearTarget)
            ? row.NearTarget.ToString(format, CultureInfo.InvariantCulture)
            : "none";
        string exit = double.IsFinite(row.Exit)
            ? row.Exit.ToString(format, CultureInfo.InvariantCulture)
            : "none";
        string reward = double.IsFinite(row.RewardRisk)
            ? row.RewardRisk.ToString("0.##", CultureInfo.InvariantCulture)
            : "none";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{row.State} {row.Degree} {row.CurrentWave} {row.Agree}/{row.DegreeCount} {row.Trend} target {target} exit {exit} R/R {reward}");
    }

    private static DegreeSummaryRow Row(
        CountSet counts,
        string degree,
        LatticeMember[] members,
        double lastPrice,
        double latestAtr)
    {
        string current = members.Length == 0
            ? counts.HeldPattern?.Phase.ToString() ?? counts.Held?.Phase.ToString() ?? ""
            : members
                .GroupBy(member => member.Count.Phase)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .First()
                .Key
                .ToString();
        int agree = members.Count(member => member.Count.Phase.ToString() == current);
        string trend = members.Length == 0 ? "Split" : Consensus(members);
        double exit = double.NaN;
        double target = double.NaN;
        if (members.Length > 0)
        {
            Pattern preferred = Preferred(counts, degree, members);
            exit = preferred.InvalidationPrice;
            if (trend is "Up" or "Down")
            {
                ImpliedTrend wanted = trend == "Up" ? ImpliedTrend.Up : ImpliedTrend.Down;
                double[] prices = members
                    .Where(member => member.Trend == wanted)
                    .Select(member => NearTarget(member.Count, latestAtr))
                    .Where(double.IsFinite)
                    .OrderBy(price => price)
                    .ToArray();
                if (prices.Length > 0)
                    target = Median(prices);
            }
        }

        string state = counts.Held is null ? HoldLabel.Proposal : HoldLabel.Held;
        if (counts.Held is not null && string.Equals(counts.Held.Degree, degree, StringComparison.Ordinal))
        {
            if (counts.HoldNeedsReview || counts.HeldPattern is null)
            {
                exit = double.NaN;
                target = double.NaN;
            }
            else
            {
                exit = counts.HeldPattern.InvalidationPrice;
                target = NearTarget(counts.HeldPattern, latestAtr);
                current = counts.HeldPattern.Phase.ToString();
                agree = members.Count(member => member.Count.Phase.ToString() == current);
            }
        }

        double rewardRisk = double.NaN;
        if (double.IsFinite(lastPrice) && double.IsFinite(target) && double.IsFinite(exit))
        {
            double risk = Math.Abs(lastPrice - exit);
            if (risk > 0)
                rewardRisk = Math.Abs(target - lastPrice) / risk;
        }

        return new DegreeSummaryRow(degree, current, agree, members.Length, trend, target, exit, rewardRisk, state);
    }

    private static string Consensus(LatticeMember[] members)
    {
        int up = members.Count(member => member.Trend == ImpliedTrend.Up);
        int down = members.Count(member => member.Trend == ImpliedTrend.Down);
        int directional = up + down;
        if (directional > 0 && up > directional / 2.0)
            return "Up";
        if (directional > 0 && down > directional / 2.0)
            return "Down";
        return "Split";
    }

    private static Pattern Preferred(CountSet counts, string degree, LatticeMember[] members)
    {
        if (counts.Primary is Pattern primary && string.Equals(primary.Degree, degree, StringComparison.Ordinal))
            return primary;
        return members
            .OrderByDescending(member => member.RankingScore)
            .ThenBy(member => member.Id, StringComparer.Ordinal)
            .First()
            .Count;
    }

    private static double NearTarget(Pattern count, double latestAtr)
    {
        IReadOnlyList<ChartLine> targets = SceneBuilder.Targets(count, latestAtr);
        if (targets.Count == 0)
            return double.NaN;

        ChartLine zone = targets[0];
        double low = Math.Min(zone.Price1, zone.Price2);
        double high = Math.Max(zone.Price1, zone.Price2);
        return Math.Abs(low - count.End.Price) <= Math.Abs(high - count.End.Price) ? low : high;
    }

    private static double Median(double[] sorted)
    {
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    private static int DegreeIndex(string degree)
    {
        int index = Array.IndexOf(Degree.SmallestToLargest, degree);
        return index < 0 ? int.MaxValue : index;
    }
}
