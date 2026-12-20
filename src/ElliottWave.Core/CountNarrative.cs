using System.Globalization;

namespace ElliottWave;

/// <summary>
/// Formats the count the analyzer already chose. It does not rank or rescan.
/// </summary>
public static class CountNarrative
{
    public static IReadOnlyList<string> Sentences(CountSet counts, CountSlot slot, string priceFormat = "0.########")
    {
        ArgumentNullException.ThrowIfNull(counts);
        Pattern? selected = counts.Choose(slot);
        if (selected is null)
            return [];

        return
        [
            Preferred(selected),
            Alternate(counts, slot),
            Invalidation(selected, priceFormat),
            NextWave(selected),
        ];
    }

    private static string Preferred(Pattern count)
    {
        string direction = count.Direction == WaveDirection.Bullish ? "bullish" : "bearish";
        return $"Preferred reading: {count.Degree} {Family(count.Family)}, {direction}, phase {count.Phase}.";
    }

    private static string Alternate(CountSet counts, CountSlot slot)
    {
        if (slot == CountSlot.Alternate)
        {
            if (counts.Primary is not Pattern primary)
                return "No diverse alternate.";
            string direction = primary.Direction == WaveDirection.Bullish ? "bullish" : "bearish";
            return $"Primary reading: {primary.Degree} {Family(primary.Family)}, {direction}, phase {primary.Phase}.";
        }

        if (counts.Alternate is not Pattern alternate)
            return "No diverse alternate.";

        string side = alternate.Direction == WaveDirection.Bullish ? "bullish" : "bearish";
        return $"Alternate reading: {alternate.Degree} {Family(alternate.Family)}, {side}, phase {alternate.Phase}.";
    }

    private static string Invalidation(Pattern count, string priceFormat)
    {
        if (!double.IsFinite(count.InvalidationPrice) || count.InvalidationRule.Length == 0)
            return "Invalidation: none stored.";

        string price = count.InvalidationPrice.ToString(string.IsNullOrWhiteSpace(priceFormat) ? "0.########" : priceFormat, CultureInfo.InvariantCulture);
        return $"Invalidation {price}: {count.InvalidationRule}.";
    }

    private static string NextWave(Pattern count)
    {
        if (count.Phase != PatternPhase.Complete)
            return "Next: " + After(count.Phase) + ".";

        if (IsMotive(count.Family))
        {
            string opposite = count.Direction == WaveDirection.Bullish ? "bearish" : "bullish";
            return $"Next: the pattern is complete, and the next structure is a {opposite} correction.";
        }

        string trend = count.Direction == WaveDirection.Bullish ? "bearish" : "bullish";
        return $"Next: the pattern is complete, and the next structure is a {trend} motive wave in the direction of the larger trend.";
    }

    private static string After(PatternPhase phase) => phase switch
    {
        PatternPhase.Wave1 => "wave 2",
        PatternPhase.Wave2 => "wave 3",
        PatternPhase.Wave3 => "wave 4",
        PatternPhase.Wave4 => "wave 5",
        PatternPhase.Wave5 => "the end of wave 5",
        PatternPhase.WaveA => "wave B",
        PatternPhase.WaveB => "wave C",
        PatternPhase.WaveC => "wave D",
        PatternPhase.WaveD => "wave E",
        PatternPhase.WaveE => "the end of wave E",
        PatternPhase.Connector => "the next corrective leg",
        _ => "the next wave",
    };

    private static bool IsMotive(PatternFamily family) =>
        family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal;

    private static string Family(PatternFamily family) => family switch
    {
        PatternFamily.Impulse => "impulse",
        PatternFamily.Zigzag => "zigzag",
        PatternFamily.DoubleZigzag => "double zigzag",
        PatternFamily.TripleZigzag => "triple zigzag",
        PatternFamily.RegularFlat => "regular flat",
        PatternFamily.ExpandedFlat => "expanded flat",
        PatternFamily.RunningFlat => "running flat",
        PatternFamily.ContractingTriangle => "contracting triangle",
        PatternFamily.BarrierTriangle => "barrier triangle",
        PatternFamily.ExpandingTriangle => "expanding triangle",
        PatternFamily.ContractingDiagonal => "contracting diagonal",
        PatternFamily.ExpandingDiagonal => "expanding diagonal",
        PatternFamily.DoubleThree => "double three",
        PatternFamily.TripleThree => "triple three",
        _ => family.ToString(),
    };
}
