using Xunit;

namespace ElliottWave.Tests;

public class RareFamilyRankingTests
{
    [Fact]
    public void Rare_family_penalty_changes_ranking_only()
    {
        Pattern rare = Hand(PatternFamily.TripleZigzag, 50, [0, 2, 4, 6, 8, 10], [100, 120, 110, 140, 125, 160]);
        Pattern common = Hand(PatternFamily.Zigzag, 47, [0, 4, 7, 10], [100, 140, 125, 160]);

        Assert.Equal(50, rare.NormalizedScore);
        Assert.Equal(47, common.NormalizedScore);
        Assert.Equal(46, PatternRank.RankingScore(rare));
        Assert.Equal(47, PatternRank.RankingScore(common));

        CountSet chosen = PatternRank.Choose([rare, common], lastPrice: 200, latestSwingBar: 10);
        Assert.NotNull(chosen.Primary);
        Assert.Equal(PatternFamily.Zigzag, chosen.Primary.Family);
        Assert.Equal(47, chosen.Primary.NormalizedScore);
        Assert.Equal(50, rare.NormalizedScore);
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
}
