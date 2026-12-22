using Xunit;

namespace ElliottWave.Tests;

public class ChildScoreRankingTests
{
    [Fact]
    public void Nested_parent_ranking_includes_child_scores()
    {
        Pattern weakerChildren = Parent(score: 60, childScore: 40);
        Pattern strongerChildren = Parent(score: 60, childScore: 90);

        Assert.Equal(weakerChildren.NormalizedScore, strongerChildren.NormalizedScore);
        Assert.True(PatternRank.RankingScore(strongerChildren) > PatternRank.RankingScore(weakerChildren));

        CountSet chosen = PatternRank.Choose([weakerChildren, strongerChildren], lastPrice: 200, latestSwingBar: 10);
        Assert.NotNull(chosen.Primary);
        Assert.Same(strongerChildren, chosen.Primary);
        Assert.Equal(60, chosen.Primary.NormalizedScore);

        List<Pattern> kept = PatternRank.TakeBest([weakerChildren, strongerChildren], 1);
        Assert.Single(kept);
        Assert.Same(strongerChildren, kept[0]);
    }

    private static Pattern Parent(double score, double childScore)
    {
        Pattern child = Hand(PatternFamily.Zigzag, childScore, [0, 2, 4, 10], [100, 120, 110, 140], []);
        return Hand(PatternFamily.Impulse, score, [0, 2, 4, 6, 8, 10], [100, 120, 110, 140, 125, 160], [child]);
    }

    private static Pattern Hand(PatternFamily family, double score, int[] bars, double[] prices, Pattern[] children)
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
            children,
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
}
