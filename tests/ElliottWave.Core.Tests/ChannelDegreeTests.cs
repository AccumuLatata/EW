using Xunit;

namespace ElliottWave.Tests;

public class ChannelDegreeTests
{
    [Fact]
    public void Top_channel_degree_draws_the_shown_count_only()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        Assert.NotNull(counts.Alternate);
        Assert.Equal(2, counts.Primary.Channels.Count);
        Assert.All(counts.Primary.Channels, channel =>
            Assert.Contains(counts.Primary.Children, child => child.Channels.Any(owned =>
                owned.Name == channel.Name
                && owned.Base.Bar1 == channel.Base.Bar1
                && owned.Base.Bar2 == channel.Base.Bar2)));

        ChartScene primary = SceneBuilder.Build(counts.Primary, Intraday(ChannelDegree.Top));
        Assert.DoesNotContain(primary.Lines, line => line.Kind == StrokeKind.Channel);

        Assert.Equal(PatternFamily.Zigzag, counts.Alternate.Family);
        Assert.Equal(8, counts.Alternate.Origin.BarIndex);
        Assert.Equal(21, counts.Alternate.End.BarIndex);
        Assert.Single(counts.Alternate.Channels);
        ChartScene alternate = SceneBuilder.Build(counts.Alternate, Intraday(ChannelDegree.Top));
        ChartLine[] channels = alternate.Lines.Where(line => line.Kind == StrokeKind.Channel).ToArray();
        Assert.Equal(2, channels.Length);
        Assert.All(channels, line => Assert.Equal("Minuette", line.Degree));
    }

    [Fact]
    public void All_visible_channel_degree_draws_child_channels()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        Assert.NotNull(counts.Alternate);

        ChartScene alternate = SceneBuilder.Build(counts.Alternate, Intraday(ChannelDegree.AllVisible));
        Assert.True(alternate.Lines.Count(line => line.Kind == StrokeKind.Channel) > 2);

        ChartScene omitted = SceneBuilder.Build(
            counts.Primary,
            new SceneOptions(false, true, false, ShowInvalidation: true, ShowTargets: false, VisibleDegrees: Visible(), ShowContext: true),
            context: counts.Context);
        Assert.Equal(4, omitted.Lines.Count(line => line.Kind == StrokeKind.Channel));
    }

    [Fact]
    public void Hidden_shown_degree_draws_no_top_channel()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Alternate);
        ChartScene scene = SceneBuilder.Build(
            counts.Alternate,
            new SceneOptions(
                false,
                true,
                false,
                VisibleDegrees: new HashSet<string> { "Subminuette" },
                ChannelDegree: ChannelDegree.Top));
        Assert.DoesNotContain(scene.Lines, line => line.Kind == StrokeKind.Channel);
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static HashSet<string> Visible() => ["Subminuette", "Minuette", "Minute"];

    private static SceneOptions Intraday(ChannelDegree degree) =>
        new(false, true, false, ShowInvalidation: true, ShowTargets: false, VisibleDegrees: Visible(), ShowContext: true, ChannelDegree: degree);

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
