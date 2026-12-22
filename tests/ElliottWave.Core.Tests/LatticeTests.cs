using Xunit;

namespace ElliottWave.Tests;

public class LatticeTests
{
    [Fact]
    public void Lattice_keeps_more_than_two_counts()
    {
        double[] prices =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);
        Assert.NotNull(counts.Alternate);
        Assert.True(counts.Members.Count > 2);
        Assert.True(counts.Members.Count <= PatternRank.LatticeCap);
        Assert.Equal(LatticeMember.StableId(counts.Primary), counts.Members[0].Id);
        Assert.Contains(counts.Members, member => member.Id == LatticeMember.StableId(counts.Alternate));
        Assert.Equal(counts.Members.Count, counts.Members.Select(member => member.Id).Distinct(StringComparer.Ordinal).Count());

        LatticeMember primary = counts.Members[0];
        Assert.Equal(counts.Primary.Family, primary.Family);
        Assert.Equal(counts.Primary.Degree, primary.Degree);
        Assert.Equal(PatternRank.RankingScore(counts.Primary), primary.RankingScore);
        Assert.Equal(counts.Primary.NormalizedScore, primary.NormalizedScore);
        Assert.Equal(counts.Primary.InvalidationPrice, primary.InvalidationPrice);
        Assert.Equal(CountNarrative.NextWaveSentence(counts.Primary), primary.NextWave);
        Assert.Equal(Trend.Of(counts.Primary), primary.Trend);
        Assert.Equal(counts.Primary, primary.Count);
        Assert.Equal(primary, counts.Find(primary.Id));
    }
}
