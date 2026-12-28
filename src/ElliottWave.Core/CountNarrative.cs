using System.Globalization;

namespace ElliottWave;

/// <summary>
/// Formats the count the analyzer already chose. It does not rank or rescan.
/// </summary>
public static class CountNarrative
{
    public static IReadOnlyList<string> Sentences(CountSet counts, CountSlot slot, string priceFormat = "0.########") =>
        SentencesFor(counts, slot, latticeId: null, priceFormat);

    public static IReadOnlyList<string> SentencesFor(CountSet counts, CountSlot slot, string? latticeId, string priceFormat = "0.########")
    {
        ArgumentNullException.ThrowIfNull(counts);
        Pattern? selected = counts.ScenarioPattern ?? (counts.Held is not null
            ? counts.HeldPattern
            : string.IsNullOrWhiteSpace(latticeId) ? counts.Choose(slot) : counts.Choose(latticeId));
        if (selected is null)
            return [];

        bool preferred = string.IsNullOrWhiteSpace(latticeId)
            ? slot != CountSlot.Alternate
            : latticeId is "Primary" or "Preferred" || (counts.Primary is not null && LatticeMember.StableId(counts.Primary) == latticeId);
        bool alternate = !preferred && (slot == CountSlot.Alternate || latticeId == "Alternate" || (counts.Alternate is not null && LatticeMember.StableId(counts.Alternate) == latticeId));
        string label = preferred ? "Preferred reading" : alternate ? "Alternate reading" : "Selected reading";
        string reading = Reading(label, selected);
        if (HoldLabel.Name(counts) is string proposal)
            reading = proposal + ". " + reading;
        return
        [
            reading,
            OtherReading(counts, preferred ? CountSlot.Primary : alternate ? CountSlot.Alternate : CountSlot.Primary),
            Invalidation(selected, priceFormat),
            NextWave(selected),
        ];
    }

    private static string Reading(string label, Pattern count)
    {
        string direction = count.Direction == WaveDirection.Bullish ? "bullish" : "bearish";
        return $"{label}: {count.Degree} {Family(count.Family)}, {direction}, phase {count.Phase}.";
    }

    private static string OtherReading(CountSet counts, CountSlot slot)
    {
        if (slot == CountSlot.Alternate)
        {
            if (counts.Primary is not Pattern primary)
                return "No diverse alternate.";
            return Reading("Primary reading", primary);
        }

        if (counts.Alternate is not Pattern alternate)
            return "No diverse alternate.";

        return Reading("Alternate reading", alternate);
    }

    private static string Invalidation(Pattern count, string priceFormat)
    {
        if (!double.IsFinite(count.InvalidationPrice) || count.InvalidationRule.Length == 0)
            return "Invalidation: none stored.";

        string price = count.InvalidationPrice.ToString(string.IsNullOrWhiteSpace(priceFormat) ? "0.########" : priceFormat, CultureInfo.InvariantCulture);
        string rule = count.InvalidationRule.TrimEnd('.');
        return $"Invalidation {price}: {rule}.";
    }

    public static string NextWaveSentence(Pattern count) => NextWave(count);

    /// <summary>
    /// Direction of the next wave. A completed count points opposite its own direction.
    /// An open count points with the wave that is still due.
    /// </summary>
    public static ImpliedTrend NextWaveDirection(Pattern count)
    {
        ArgumentNullException.ThrowIfNull(count);
        if (count.Phase == PatternPhase.Complete)
            return Opposite(count.Direction);

        return After(count) switch
        {
            "wave 2" or "wave 4" or "wave B" or "wave D" or "wave B of the unfinished last leg" => Opposite(count.Direction),
            "wave 3" or "wave 5" or "wave C" or "wave E"
                or "the end of wave 5" or "the end of wave C" or "the end of wave E"
                or "wave C of the unfinished last leg" or "the end of the unfinished last leg"
                or "the next corrective leg" => Same(count.Direction),
            _ => ImpliedTrend.Neutral,
        };
    }

    private static ImpliedTrend Same(WaveDirection direction) =>
        direction == WaveDirection.Bullish ? ImpliedTrend.Up : ImpliedTrend.Down;

    private static ImpliedTrend Opposite(WaveDirection direction) =>
        direction == WaveDirection.Bullish ? ImpliedTrend.Down : ImpliedTrend.Up;

    private static string NextWave(Pattern count)
    {
        if (count.Phase != PatternPhase.Complete)
            return "Next: " + After(count) + ".";

        if (IsMotive(count.Family))
        {
            string opposite = count.Direction == WaveDirection.Bullish ? "bearish" : "bullish";
            return $"Next: the pattern is complete, and the next structure is a {opposite} correction.";
        }

        string trend = count.Direction == WaveDirection.Bullish ? "bearish" : "bullish";
        return $"Next: the pattern is complete, and the next structure is a {trend} motive wave in the direction of the larger trend.";
    }

    private static string After(Pattern count) => count.Phase switch
    {
        PatternPhase.Wave1 => "wave 2",
        PatternPhase.Wave2 => "wave 3",
        PatternPhase.Wave3 => "wave 4",
        PatternPhase.Wave4 => "wave 5",
        PatternPhase.Wave5 => "the end of wave 5",
        PatternPhase.WaveA => "wave B",
        PatternPhase.WaveB => "wave C",
        PatternPhase.WaveC when IsTriangle(count.Family) => "wave D",
        PatternPhase.WaveC when IsCombination(count.Family) => CombinationNext(count),
        PatternPhase.WaveC => "the end of wave C",
        PatternPhase.WaveD => "wave E",
        PatternPhase.WaveE => "the end of wave E",
        PatternPhase.Connector => "the next corrective leg",
        _ => "the next wave",
    };

    private static bool IsTriangle(PatternFamily family) =>
        family is PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle;

    private static bool IsCombination(PatternFamily family) =>
        family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree;

    private static string CombinationNext(Pattern count)
    {
        int pivots = count.Pivots.Count;
        if (pivots is 6 or 10)
            return "wave B of the unfinished last leg";
        if (pivots is 7 or 11)
            return "wave C of the unfinished last leg";
        return "the end of the unfinished last leg";
    }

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
