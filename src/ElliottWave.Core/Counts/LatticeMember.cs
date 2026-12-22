namespace ElliottWave;

/// <summary>
/// One stored lattice reading. The chart reads this member. It does not invent one.
/// </summary>
public sealed record LatticeMember(
    string Id,
    PatternFamily Family,
    string Degree,
    double RankingScore,
    double NormalizedScore,
    double InvalidationPrice,
    string NextWave,
    ImpliedTrend Trend,
    Pattern Count)
{
    public static string StableId(Pattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        string pivots = string.Join(",", pattern.Pivots.Select(pivot => pivot.BarIndex));
        return $"{pattern.Family}|{pattern.Degree}|{pattern.Origin.BarIndex}|{pattern.End.BarIndex}|{pivots}";
    }

    public static LatticeMember From(Pattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return new LatticeMember(
            StableId(pattern),
            pattern.Family,
            pattern.Degree,
            PatternRank.RankingScore(pattern),
            pattern.NormalizedScore,
            pattern.InvalidationPrice,
            CountNarrative.NextWaveSentence(pattern),
            ElliottWave.Trend.Of(pattern),
            pattern);
    }
}
