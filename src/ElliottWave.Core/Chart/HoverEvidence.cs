using System.Globalization;

namespace ElliottWave;

/// <summary>
/// Chooses the stored fibs and target a hover hit may paint. It does not score or call Analyze.
/// </summary>
public static class HoverEvidence
{
    public static IReadOnlyList<ChartLine> Select(Pattern? shown, HoverHit? hit, bool channelHit, double latestAtr = double.NaN)
    {
        if (shown is null || hit is null || hit.Value.Context || channelHit)
            return [];

        Pattern? owner = Owner(shown, hit.Value.Degree, hit.Value.BarIndex);
        if (owner is null)
            return [];

        var lines = new List<ChartLine>();
        int pivot = PivotIndex(owner, hit.Value.BarIndex);
        foreach (string name in MappedNames(owner, pivot))
            AddFiltered(owner, name, lines);

        if (!hit.Value.Context
            && string.Equals(hit.Value.Degree, shown.Degree, StringComparison.Ordinal)
            && hit.Value.BarIndex == shown.End.BarIndex)
        {
            lines.AddRange(SceneBuilder.Targets(shown, latestAtr));
        }

        return lines;
    }

    private static Pattern? Owner(Pattern shown, string degree, int barIndex)
    {
        var matches = new List<Pattern>();
        Collect(shown, degree, barIndex, matches);
        if (matches.Count == 0)
            return null;
        if (matches.Contains(shown))
            return shown;
        return matches
            .OrderByDescending(pattern => Array.IndexOf(Degree.SmallestToLargest, pattern.Degree))
            .First();
    }

    private static void Collect(Pattern pattern, string degree, int barIndex, List<Pattern> matches)
    {
        if (string.Equals(pattern.Degree, degree, StringComparison.Ordinal)
            && pattern.Pivots.Any(pivot => pivot.BarIndex == barIndex))
        {
            matches.Add(pattern);
        }

        foreach (Pattern child in pattern.Children)
            Collect(child, degree, barIndex, matches);
    }

    private static int PivotIndex(Pattern pattern, int barIndex)
    {
        for (int i = 0; i < pattern.Pivots.Count; i++)
        {
            if (pattern.Pivots[i].BarIndex == barIndex)
                return i;
        }

        return -1;
    }

    private static IEnumerable<string> MappedNames(Pattern pattern, int pivot)
    {
        if (pivot < 0)
            yield break;

        bool motive = pattern.Family == PatternFamily.Impulse
            || ((pattern.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal) && pattern.Pivots.Count < 6);
        if (motive)
        {
            if (pivot == 2)
                yield return "Wave 2 of wave 1";
            else if (pivot == 3)
                yield return "Wave 3 extension of wave 1";
            else if (pivot == 4)
                yield return "Wave 4 of wave 3";
            else if (pivot == 5 && pattern.Family == PatternFamily.Impulse)
            {
                yield return "Wave 5 versus wave 1";
                yield return "Wave 5 net travel";
                yield return "Equality of wave 1 and wave 5";
                yield return "Equality of wave 3 and wave 5";
            }

            yield break;
        }

        bool partialCombination = pattern.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag
            && !pattern.Fibs.Any(fib => fib.Name == "Y of W");
        bool corrective = pattern.Family is PatternFamily.Zigzag
            or PatternFamily.RegularFlat
            or PatternFamily.ExpandedFlat
            or PatternFamily.RunningFlat
            || PatternPositions.IsTriangle(pattern)
            || partialCombination;
        if (corrective)
        {
            if (pivot == 2)
                yield return "B of A";
            else if (pivot == 3)
                yield return "C of A";
            yield break;
        }

        if (pattern.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag && pivot == YPivot(pattern))
            yield return "Y of W";
    }

    private static int YPivot(Pattern pattern) =>
        pattern.Family == PatternFamily.TripleZigzag ? 11 : 7;

    private static void AddFiltered(Pattern pattern, string name, List<ChartLine> lines)
    {
        if (!GuidelinePass.IsPriceLevel(name))
            return;

        FibEvidence[] group = pattern.Fibs.Where(fib => fib.Name == name).ToArray();
        if (group.Length == 0)
            return;

        FibEvidence nearest = group.MinBy(fib => fib.Deviation)!;
        foreach (FibEvidence fib in group.Where(fib => fib.Deviation <= 0.12 || ReferenceEquals(fib, nearest)))
        {
            lines.Add(new ChartLine(
                StrokeKind.Fibonacci,
                fib.FromTime,
                fib.LevelPrice,
                fib.ToTime,
                fib.LevelPrice,
                $"{fib.Name} {fib.ExpectedRatio.ToString("0.###", CultureInfo.InvariantCulture)}",
                Degree: pattern.Degree));
        }
    }
}
