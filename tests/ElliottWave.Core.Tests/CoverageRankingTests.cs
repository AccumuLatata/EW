using Xunit;

namespace ElliottWave.Tests;

public class CoverageRankingTests
{
    [Fact]
    public void Coverage_prefers_the_motive_that_contains_the_corrective()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);
        Assert.True(NestedImpulseScore() >= PatternRank.CoverageScoreFloor);
        Assert.NotNull(counts.Alternate);
        Assert.True(PatternRank.StructurallyDifferent(counts.Alternate, counts.Primary));
    }

    [Fact]
    public void Clean_impulse_is_primary_when_it_covers_the_zigzag()
    {
        Bar[] bars = Points(CleanImpulse);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, Depth1());
        Pattern covering = CoveringImpulse(bars, 0.05);

        Assert.True(covering.NormalizedScore >= PatternRank.CoverageScoreFloor);
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal(5, counts.Primary.End.BarIndex);
    }

    [Fact]
    public void Weak_motive_below_the_floor_does_not_use_coverage()
    {
        Pattern motive = Hand(
            PatternFamily.Impulse,
            39,
            [0, 2, 4, 6, 8, 10],
            [100, 120, 110, 140, 130, 160]);
        Pattern corrective = Hand(
            PatternFamily.Zigzag,
            70,
            [4, 6, 8, 10],
            [110, 140, 130, 160]);

        CountSet counts = PatternRank.Choose([motive, corrective], lastPrice: 200, latestSwingBar: 10);

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Zigzag, counts.Primary.Family);
        Assert.Equal(70, counts.Primary.NormalizedScore);
    }

    [Fact]
    public void Corrective_stays_primary_when_no_motive_covers_it()
    {
        double[] prices = [100, 124, 108, 134];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();

        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, Depth1());
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Zigzag, counts.Primary.Family);
        Assert.Equal(bars[^1].Index, counts.Primary.End.BarIndex);

        List<Pattern> candidates = AnalyzerCandidates(bars);
        Assert.Contains(
            candidates,
            pattern => pattern.End.BarIndex == counts.Primary.End.BarIndex
                && pattern.Family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal);
        Assert.DoesNotContain(candidates, motive => Covers(motive, counts.Primary));
    }

    [Fact]
    public void Decline_then_correction_keeps_the_latest_corrective()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());

        Assert.NotNull(counts.Primary);
        Assert.Equal(8, counts.Primary.End.BarIndex);
        Assert.Equal(PatternFamily.BarrierTriangle, counts.Primary.Family);
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] DeclineThenCorrection = [400, 340, 370, 280, 310, 240, 280, 255, 300];

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static double NestedImpulseScore()
    {
        Bar[] bars = Points(NestedImpulse);
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        var scanned = ImpulseScanner.Find(bars, swings, 5);
        scanned.AddRange(CorrectiveScanner.Find(bars, swings, 5));
        scanned.AddRange(TriangleScanner.Find(swings, 5, scanned));
        scanned.AddRange(DiagonalScanner.Find(swings, 5));
        List<Pattern> found = NestedSearch.Complete(bars, swings, scanned, 3, Degree.Minute);
        double[] atr = Atr.Wilder(bars, 3);
        found = GuidelinePass.Apply(found, 0.01, atr[^1]);
        Pattern? impulse = found.FirstOrDefault(pattern =>
            pattern.Family == PatternFamily.Impulse && pattern.Origin.BarIndex == 0 && pattern.End.BarIndex == 21);
        Assert.NotNull(impulse);
        return impulse.NormalizedScore;
    }

    private static List<Pattern> AnalyzerCandidates(Bar[] bars)
    {
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        var scanned = ImpulseScanner.Find(bars, swings, 5);
        scanned.AddRange(CorrectiveScanner.Find(bars, swings, 5));
        scanned.AddRange(TriangleScanner.Find(swings, 5, scanned));
        scanned.AddRange(DiagonalScanner.Find(swings, 5));
        List<Pattern> found = NestedSearch.Complete(bars, swings, scanned, 1, Degree.Minute);
        double[] atr = Atr.Wilder(bars, 3);
        found = GuidelinePass.Apply(found, 0.01, atr[^1]);
        var childPool = new List<Pattern>();
        foreach (Pattern pattern in found)
            Walk(pattern, childPool);
        childPool.AddRange(scanned);
        List<Pattern> phases = PhaseBuilder.Build(bars, swings, Degree.Minute, bars[^1].Index, 1, childPool);
        for (int i = 0; i < phases.Count; i++)
            phases[i] = PhaseScore.Apply(phases[i], bars);
        phases = GuidelinePass.Apply(phases, 0.01, atr[^1]);
        found.AddRange(phases);
        for (int i = 0; i < found.Count; i++)
            found[i] = LiveRules.Apply(found[i], 0.01, bars[^1].Index);
        return found;
    }

    private static void Walk(Pattern pattern, List<Pattern> all)
    {
        all.Add(pattern);
        foreach (Pattern child in pattern.Children)
            Walk(child, all);
    }

    private static bool Covers(Pattern motive, Pattern corrective)
    {
        if (motive.Family is not (PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal))
            return false;
        if (corrective.Family is PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
            return false;
        if (motive.NormalizedScore < PatternRank.CoverageScoreFloor)
            return false;
        if (motive.End.BarIndex != corrective.End.BarIndex)
            return false;
        if (motive.Children.Count > 0
            && corrective.Origin.BarIndex == motive.Origin.BarIndex
            && corrective.End.BarIndex == motive.End.BarIndex)
            return true;
        if (motive.Origin.BarIndex >= corrective.Origin.BarIndex)
            return false;
        return corrective.Pivots.All(pivot => motive.Pivots.Any(item => item.BarIndex == pivot.BarIndex && item.Price == pivot.Price));
    }

    private static Pattern CoveringImpulse(Bar[] bars, double multiple)
    {
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, multiple));
        List<Pattern> found = ImpulseScanner.Find(bars, swings, 5);
        double[] atr = Atr.Wilder(bars, 3);
        found = GuidelinePass.Apply(found, 0.01, atr[^1]);
        Pattern? impulse = found
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.Origin.BarIndex == 0 && pattern.End.BarIndex == bars[^1].Index);
        Assert.NotNull(impulse);
        return impulse;
    }

    private static Pattern Hand(PatternFamily family, double score, int[] bars, double[] prices)
    {
        Swing[] pivots = prices.Select((price, i) => new Swing(
            i,
            bars[i],
            DateTime.UnixEpoch.AddMinutes(bars[i]),
            price,
            i % 2 == 0 ? SwingKind.Low : SwingKind.High,
            false)).ToArray();

        return new Pattern(
            family,
            WaveDirection.Bullish,
            Pattern.UnassignedDegree,
            pivots,
            [],
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            false,
            score,
            score,
            prices[0],
            "fixture",
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
    }

    private static Bar[] Points(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
