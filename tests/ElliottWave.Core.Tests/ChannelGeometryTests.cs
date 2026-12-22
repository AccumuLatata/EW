using Xunit;

namespace ElliottWave.Tests;

public class ChannelGeometryTests
{
    // The returned GapImpulse count is the impulse from bar 2 to bar 5 and has no channel.
    // The base channel is taken from the impulse ImpulseScanner.Find returns, ending on bar 5.
    [Fact]
    public void Gap_channel_passes_through_wave_two()
    {
        Bar[] bars = GapBars([100, 120, 110, 160, 145, 175]);
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        Pattern? impulse = ImpulseScanner.Find(bars, swings, 5)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.End.BarIndex == 5);

        Assert.NotNull(impulse);
        Assert.Equal(2, impulse.Pivots[2].BarIndex);
        ChartScene scene = SceneBuilder.Build(impulse, new SceneOptions(false, true, false));
        ChartLine channel = scene.Lines.Single(line => line.Kind == StrokeKind.Channel && line.Label == "Base channel base");
        Assert.Equal(impulse.Pivots[0].BarIndex, channel.Bar1);
        Assert.Equal(impulse.Pivots[5].BarIndex, channel.Bar2);

        Bar wave2 = bars[impulse.Pivots[2].BarIndex];
        double fraction = (wave2.Index - channel.Bar1!.Value) / (double)(channel.Bar2!.Value - channel.Bar1.Value);
        double drawn = channel.Price1 + (fraction * (channel.Price2 - channel.Price1));
        double epsilon = Math.Max(1e-8, Math.Abs(wave2.Low) * 1e-9);
        Assert.True(Math.Abs(drawn - wave2.Low) <= epsilon);
    }

    [Fact]
    public void Triangle_boundaries_store_bar_indexes()
    {
        Pattern? triangle = Triangle.Classify(WaveDirection.Bullish, [
            new Swing(0, 0, DateTime.UnixEpoch, 90, SwingKind.Low, false),
            new Swing(1, 10, DateTime.UnixEpoch.AddMinutes(10), 140, SwingKind.High, false),
            new Swing(2, 20, DateTime.UnixEpoch.AddMinutes(20), 100, SwingKind.Low, false),
            new Swing(3, 30, DateTime.UnixEpoch.AddMinutes(30), 120, SwingKind.High, false),
            new Swing(4, 32, DateTime.UnixEpoch.AddMinutes(32), 116, SwingKind.Low, false),
            new Swing(5, 40, DateTime.UnixEpoch.AddMinutes(40), 118, SwingKind.High, false),
        ]);
        Assert.NotNull(triangle);
        ChartScene scene = SceneBuilder.Build(triangle, new SceneOptions(false, true, false));
        ChartLine ac = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Channel && line.Label == "A-C");
        ChartLine bd = Assert.Single(scene.Lines, line => line.Kind == StrokeKind.Channel && line.Label == "B-D");
        Assert.Equal(10, ac.Bar1);
        Assert.Equal(40, ac.Bar2);
        Assert.Equal(20, bd.Bar1);
        Assert.Equal(40, bd.Bar2);
    }

    [Fact]
    public void Child_channels_are_drawn_when_channels_are_shown()
    {
        double[] nested =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = nested.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(counts.Primary);

        ChartScene shown = SceneBuilder.Build(counts.Primary, new SceneOptions(false, true, false));
        ChartScene hidden = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false));
        ChartLine[] primaryChannels = shown.Lines.Where(line => line.Kind == StrokeKind.Channel).ToArray();

        Assert.NotEmpty(counts.Primary.Children);
        foreach (Pattern child in counts.Primary.Children)
        {
            foreach (ChannelEvidence channel in child.Channels)
            {
                Assert.Contains(primaryChannels, line => line.Label == channel.Base.Name && line.Bar1 == channel.Base.Bar1 && line.Bar2 == channel.Base.Bar2);
            }
        }

        Assert.Equal(primaryChannels.Length, primaryChannels.Select(line => (line.Label, line.Bar1, line.Bar2, line.Price1, line.Price2)).Distinct().Count());
        Assert.DoesNotContain(hidden.Lines, line => line.Kind == StrokeKind.Channel);

        Assert.NotNull(counts.Alternate);
        int alternateParentChannels = counts.Alternate.Channels.Count * 2;
        ChartScene alternateShown = SceneBuilder.Build(counts.Alternate, new SceneOptions(false, true, false));
        ChartScene alternateHidden = SceneBuilder.Build(counts.Alternate, new SceneOptions(false, false, false));
        Assert.Equal(alternateParentChannels, alternateShown.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.DoesNotContain(alternateHidden.Lines, line => line.Kind == StrokeKind.Channel);
    }

    private static Bar[] GapBars(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            if (i == 3)
                time = bars[2].TimeUtc.AddDays(2);
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
