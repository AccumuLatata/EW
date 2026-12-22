using Xunit;

namespace ElliottWave.Tests;

public class GuidelineTests
{
    [Fact]
    public void Log_scale_equates_equal_percent_moves()
    {
        double earlyLinear = GuidelineMath.Length(50, 100, logScale: false);
        double laterLinear = GuidelineMath.Length(500, 1000, logScale: false);
        double earlyLog = GuidelineMath.Length(50, 100, logScale: true);
        double laterLog = GuidelineMath.Length(500, 1000, logScale: true);

        Assert.NotEqual(earlyLinear, laterLinear);
        Assert.Equal(earlyLog, laterLog, 12);
        Assert.Equal(Math.Log(2), earlyLog, 12);

        double[] prices =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();
        var linear = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);
        CountSet nested = ElliottWaveAnalyzer.Analyze(bars, linear);
        Assert.NotNull(nested.Primary);
        Assert.Equal(PatternFamily.Impulse, nested.Primary.Family);
        Assert.Equal(0, nested.Primary.Origin.BarIndex);
        Assert.Equal(21, nested.Primary.End.BarIndex);

        CountSet logged = ElliottWaveAnalyzer.Analyze(bars, linear with { LogScale = true });
        Assert.NotNull(logged.Primary);
        Assert.False(linear.LogScale);

        FibEvidence linearWave2 = nested.Primary.Fibs.First(fib => fib.Name == "Wave 2 of wave 1" && fib.ExpectedRatio == 0.5);
        Assert.Equal(145, linearWave2.LevelPrice, 8);

        Bar[] clean = new double[] { 100, 120, 110, 160, 145, 175 }.Select((price, index) => Bar.Point(index, price)).ToArray();
        CountSet cleanLog = ElliottWaveAnalyzer.Analyze(clean, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute, LogScale: true));
        Assert.NotNull(cleanLog.Primary);
        FibEvidence wave2 = cleanLog.Primary.Fibs.First(fib => fib.Name == "Wave 2 of wave 1" && fib.ExpectedRatio == 0.5);
        Assert.Equal(120 * Math.Pow(100.0 / 120.0, 0.5), wave2.LevelPrice, 8);
        Assert.NotEqual(110, wave2.LevelPrice);

        Bar[] flatBars = new double[] { 100, 140, 90, 150 }.Select((price, index) => Bar.Point(index, price)).ToArray();
        CountSet flatLog = ElliottWaveAnalyzer.Analyze(flatBars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute, LogScale: true));
        Pattern? flat = FindFamily(flatLog.Primary, PatternFamily.ExpandedFlat)
            ?? FindFamily(flatLog.Alternate, PatternFamily.ExpandedFlat);
        Assert.NotNull(flat);
        FibEvidence b1236 = flat.Fibs.First(fib => fib.Name == "B of A" && fib.ExpectedRatio == 1.236);
        FibEvidence b1382 = flat.Fibs.First(fib => fib.Name == "B of A" && fib.ExpectedRatio == 1.382);
        Assert.Equal(140 * Math.Pow(100.0 / 140.0, 1.236), b1236.LevelPrice, 8);
        Assert.Equal(140 * Math.Pow(100.0 / 140.0, 1.382), b1382.LevelPrice, 8);
        Assert.True(b1236.LevelPrice < 100);
        Assert.True(b1382.LevelPrice < 100);

        Pattern? developingB = FindPhase(flatLog.Primary, PatternPhase.WaveB)
            ?? FindPhase(flatLog.Alternate, PatternPhase.WaveB);
        Assert.NotNull(developingB);
        FibEvidence developingRetrace = developingB.Fibs.First(fib => fib.Name == "B of A");
        Assert.Equal(1.2, developingRetrace.ActualRatio, 8);
        Assert.Equal(129.3, developingRetrace.LevelPrice, 8);

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("EmptyStatus() + (LogScale ? \", Log\" : \"\")", indicator, StringComparison.Ordinal);
        Assert.Contains("string scale = LogScale ? \", Log\" : \"\";", indicator, StringComparison.Ordinal);
    }

    private static Pattern? FindFamily(Pattern? pattern, PatternFamily family)
    {
        if (pattern is null)
            return null;
        if (pattern.Family == family && pattern.Phase == PatternPhase.Complete)
            return pattern;
        foreach (Pattern child in pattern.Children)
        {
            Pattern? found = FindFamily(child, family);
            if (found is not null)
                return found;
        }

        return pattern.Family == family ? pattern : null;
    }

    private static Pattern? FindPhase(Pattern? pattern, PatternPhase phase)
    {
        if (pattern is null)
            return null;
        if (pattern.Phase == phase)
            return pattern;
        foreach (Pattern child in pattern.Children)
        {
            Pattern? found = FindPhase(child, phase);
            if (found is not null)
                return found;
        }

        return null;
    }

    [Fact]
    public void Extension_raises_the_guideline_score()
    {
        ScoredImpulse extended = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));
        ScoredImpulse none = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 125, SwingKind.Low),
            (5, 150, SwingKind.High)));

        Assert.True(Impulse.Inspect(WaveDirection.Bullish, nonePivots()).IsValid);
        Assert.True(extended.Score > none.Score);
        Assert.Contains(extended.Fibs, fib => fib.Name == "Wave 3 extension of wave 1");

        static Swing[] nonePivots() => Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 125, SwingKind.Low),
            (5, 150, SwingKind.High));
    }

    [Fact]
    public void Diagonal_throwover_is_a_guideline()
    {
        Pattern inside = Diagonal.Classify(WaveDirection.Bullish, Pivots(
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 115, SwingKind.Low),
            (3, 135, SwingKind.High),
            (4, 122, SwingKind.Low),
            (5, 132, SwingKind.High)))!;
        Pattern beyond = Diagonal.Classify(WaveDirection.Bullish, Pivots(
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 115, SwingKind.Low),
            (3, 135, SwingKind.High),
            (4, 122, SwingKind.Low),
            (5, 141, SwingKind.High)))!;

        Assert.Equal(PatternFamily.ContractingDiagonal, beyond.Family);
        Assert.True(beyond.NormalizedScore > inside.NormalizedScore);
        Assert.Contains(beyond.Fibs, fib => fib.Name == "Throw-over" && fib.Deviation == 0);
    }

    [Fact]
    public void Triangle_e_overshoot_is_a_guideline()
    {
        Pattern triangle = Triangle.Classify(WaveDirection.Bullish, Pivots(
            (0, 90, SwingKind.Low),
            (10, 140, SwingKind.High),
            (20, 100, SwingKind.Low),
            (30, 120, SwingKind.High),
            (32, 116, SwingKind.Low),
            (40, 118, SwingKind.High)))!;

        Assert.Equal(PatternFamily.ContractingTriangle, triangle.Family);
        Assert.Contains(triangle.Fibs, fib => fib.Name == "Triangle E" && fib.Deviation == 0);
        Assert.True(triangle.NormalizedScore > 0);
        Assert.Null(Triangle.Classify(WaveDirection.Bullish, Pivots(
            (0, 90, SwingKind.Low),
            (10, 140, SwingKind.High),
            (20, 100, SwingKind.Low),
            (30, 130, SwingKind.High),
            (32, 110, SwingKind.Low),
            (40, 150, SwingKind.High))));
    }

    [Fact]
    public void Triangle_thrust_target()
    {
        Pattern triangle = Triangle.Classify(WaveDirection.Bullish, Pivots(
            (0, 90, SwingKind.Low),
            (10, 140, SwingKind.High),
            (20, 100, SwingKind.Low),
            (30, 120, SwingKind.High),
            (32, 116, SwingKind.Low),
            (40, 118, SwingKind.High)))!;
        Pattern drawn = GuidelinePass.Apply([triangle], 0.01, 0).Single();

        Assert.Equal(2, drawn.Fibs.Count(fib => fib.Name == "Triangle thrust"));
        Assert.Contains(drawn.Fibs, fib => fib.Name == "Triangle thrust" && fib.LevelPrice > triangle.End.Price);
    }

    [Fact]
    public void Combination_x_is_not_the_extended_leg()
    {
        Pattern longer = DoubleThree(
            (0, 100, SwingKind.Low),
            (1, 180, SwingKind.High),
            (2, 140, SwingKind.Low),
            (3, 200, SwingKind.High),
            (4, 70, SwingKind.Low),
            (5, 78, SwingKind.High),
            (6, 74, SwingKind.Low),
            (7, 77, SwingKind.High));
        Pattern shorter = DoubleThree(
            (0, 100, SwingKind.Low),
            (1, 180, SwingKind.High),
            (2, 140, SwingKind.Low),
            (3, 200, SwingKind.High),
            (4, 190, SwingKind.Low),
            (5, 198, SwingKind.High),
            (6, 194, SwingKind.Low),
            (7, 197, SwingKind.High));

        Assert.Equal(PatternFamily.DoubleThree, longer.Family);
        Assert.Equal(PatternFamily.DoubleThree, shorter.Family);
        Assert.True(shorter.NormalizedScore > longer.NormalizedScore);
        Assert.Contains(longer.Fibs, fib => fib.Name == "Combination X");
    }

    [Fact]
    public void Double_three_prefers_one_zigzag()
    {
        Pattern twoZigzags = DoubleThree(
            (0, 100, SwingKind.Low),
            (1, 150, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 140, SwingKind.Low),
            (5, 155, SwingKind.High),
            (6, 145, SwingKind.Low),
            (7, 158, SwingKind.High));
        Pattern mixedThree = DoubleThree(
            (0, 100, SwingKind.Low),
            (1, 150, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 140, SwingKind.Low),
            (5, 155, SwingKind.High),
            (6, 141, SwingKind.Low),
            (7, 156, SwingKind.High));

        Assert.Contains(mixedThree.Children, child => child.Family == PatternFamily.Zigzag);
        Assert.Contains(mixedThree.Children, child => child.Family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat);
        Assert.True(mixedThree.NormalizedScore > twoZigzags.NormalizedScore);
    }

    [Fact]
    public void Alternation_of_corrective_mode_scores()
    {
        Pattern impulse = ImpulseScanner.Select(Bars(Clean()), Swings(Clean())).Primary!;
        Pattern mixed = GuidelinePass.Apply([impulse with { Children = Children(impulse, sideways: true) }], 0.01, 0).Single();
        Pattern same = GuidelinePass.Apply([impulse with { Children = Children(impulse, sideways: false) }], 0.01, 0).Single();

        Assert.True(mixed.NormalizedScore > same.NormalizedScore);
        Assert.Contains(mixed.Fibs, fib => fib.Name == "Alternation of mode");
    }

    [Fact]
    public void Alternation_of_depth_scores()
    {
        ScoredImpulse wide = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 148.2, SwingKind.Low),
            (5, 175, SwingKind.High)));
        ScoredImpulse narrow = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 112.36, SwingKind.Low),
            (3, 162.36, SwingKind.High),
            (4, 143.24, SwingKind.Low),
            (5, 175, SwingKind.High)));

        Assert.True(wide.Score > narrow.Score);
    }

    [Fact]
    public void Equality_of_wave1_and_wave5_when_wave3_extends()
    {
        ScoredImpulse scored = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));

        Assert.Contains(scored.Fibs, fib => fib.Name == "Equality of wave 1 and wave 5");
        Assert.Equal(175, scored.Denominator);
    }

    [Fact]
    public void Equality_of_wave3_and_wave5_when_wave1_extends()
    {
        Swing[] pivots = Pivots(
            (0, 100, SwingKind.Low),
            (1, 150, SwingKind.High),
            (2, 140, SwingKind.Low),
            (3, 180, SwingKind.High),
            (4, 165, SwingKind.Low),
            (5, 195, SwingKind.High));

        Assert.True(Impulse.Inspect(WaveDirection.Bullish, pivots).IsValid);
        Assert.Contains(Score(pivots).Fibs, fib => fib.Name == "Equality of wave 3 and wave 5");
    }

    [Fact]
    public void Wave2_fib_is_evidence()
    {
        ScoredImpulse scored = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 112.36, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));

        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 2 of wave 1" && fib.ExpectedRatio == 0.382);
        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 2 of wave 1" && fib.ExpectedRatio == 0.382 && fib.Deviation <= 0.03);
    }

    [Fact]
    public void Wave4_past_50_percent_is_penalized_not_invalid()
    {
        Swing[] deep = Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 130, SwingKind.Low),
            (5, 175, SwingKind.High));
        Swing[] shallow = Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High));

        Assert.True(Impulse.Inspect(WaveDirection.Bullish, deep).IsValid);
        Assert.True(Score(deep).Score < Score(shallow).Score);
        Assert.True(Score(deep).Penalty > 0);
        Assert.True(Score(deep).Penalty <= Weights.DeepWave4Penalty);
    }

    [Fact]
    public void Wave3_extension_is_evidence()
    {
        ScoredImpulse scored = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));

        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 3 extension of wave 1" && fib.ExpectedRatio == 1.618);
        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 3 extension of wave 1" && fib.ExpectedRatio == 2.618);
        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 3 extension of wave 1" && fib.ExpectedRatio == 4.236);
    }

    [Fact]
    public void Wave5_relations_are_evidence()
    {
        ScoredImpulse scored = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));

        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 5 versus wave 1" && fib.ExpectedRatio == 0.618);
        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 5 versus wave 1" && fib.ExpectedRatio == 1);
        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 5 versus wave 1" && fib.ExpectedRatio == 1.618);
        Assert.Contains(scored.Fibs, fib => fib.Name == "Wave 5 net travel" && fib.ExpectedRatio == 0.618);
    }

    [Fact]
    public void Base_channel_is_evidence()
    {
        ScoredImpulse scored = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));

        ChannelEvidence basis = scored.Channels.Single(channel => channel.Name == "Base channel");
        ChannelEvidence wave4 = scored.Channels.Single(channel => channel.Name == "Wave 4 channel");
        Assert.Equal(100, basis.Base.Price1);
        Assert.Equal(120, basis.Parallel.Price1);
        Assert.Equal(120, wave4.Base.Price1);
        Assert.Equal(110, wave4.Parallel.Price1);
    }

    [Fact]
    public void Elliott_channel_is_evidence()
    {
        ScoredImpulse ordinary = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 125, SwingKind.Low),
            (5, 155, SwingKind.High)));
        ScoredImpulse steep = Score(Pivots(
            (0, 100, SwingKind.Low),
            (4, 120, SwingKind.High),
            (6, 110, SwingKind.Low),
            (10, 210, SwingKind.High),
            (12, 180, SwingKind.Low),
            (14, 220, SwingKind.High)));

        Assert.Contains(ordinary.Channels, channel => channel.Name == "Elliott channel");
        Assert.DoesNotContain(ordinary.Channels, channel => channel.Name == "Elliott channel through wave 1");
        Assert.True(Impulse.Inspect(WaveDirection.Bullish, Pivots(
            (0, 100, SwingKind.Low),
            (4, 120, SwingKind.High),
            (6, 110, SwingKind.Low),
            (10, 210, SwingKind.High),
            (12, 180, SwingKind.Low),
            (14, 220, SwingKind.High))).IsValid);
        Assert.Contains(steep.Channels, channel => channel.Name == "Elliott channel");
        Assert.Contains(steep.Channels, channel => channel.Name == "Elliott channel through wave 1");
    }

    [Fact]
    public void Fib_cluster_is_one_zone()
    {
        var levels = new[]
        {
            new FibEvidence("Wave 2 of wave 1", DateTime.UnixEpoch, DateTime.UnixEpoch, 100, 110, 0.5, 0.5, 0),
            new FibEvidence("Wave 4 of wave 3", DateTime.UnixEpoch, DateTime.UnixEpoch, 120, 110.01, 0.382, 0.4, 0.02),
            new FibEvidence("Time of waves 1 and 3", DateTime.UnixEpoch, DateTime.UnixEpoch, 100, 110, 1, 1, 0),
        };

        FibEvidence? zone = GuidelinePass.Cluster(levels, 0.02);

        Assert.NotNull(zone);
        Assert.Equal("Fib cluster", zone.Name);
        Assert.Equal(110.005, zone.LevelPrice, precision: 3);
        Assert.Null(GuidelinePass.Cluster(levels, 0.001));
        FibEvidence[] sameProjection =
        [
            new("Equality of wave 1 and wave 5", DateTime.UnixEpoch, DateTime.UnixEpoch, 145, 165, 1, 1, 0),
            new("Wave 5 versus wave 1", DateTime.UnixEpoch, DateTime.UnixEpoch, 145, 165, 1, 1, 0),
        ];
        FibEvidence[] differentRatios =
        [
            new("Equality of wave 3 and wave 5", DateTime.UnixEpoch, DateTime.UnixEpoch, 220, 281.8, 1, 1, 0),
            new("Wave 5 versus wave 1", DateTime.UnixEpoch, DateTime.UnixEpoch, 220, 281.8, 0.618, 0.62, 0),
        ];
        Assert.Null(GuidelinePass.Cluster(sameProjection, 0.25));
        Assert.NotNull(GuidelinePass.Cluster(differentRatios, 0.25));
    }

    [Fact]
    public void Time_ratio_weight_is_below_price()
    {
        Assert.True(Weights.TimeRatio < Weights.Wave2Fib);
        Assert.True(Weights.TimeRatio < Weights.Wave4Fib);
        Assert.Equal(5, Weights.TimeRatio);
        ScoredImpulse scored = Score(Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));
        Assert.Contains(scored.Fibs, fib => fib.Name == "Time of waves 1 and 3");
    }

    [Fact]
    public void Wave3_volume_peak_scores()
    {
        Swing[] pivots = Pivots(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High));
        Bar[] peak = VolumeBars(pivots, 1, 5, 1);
        Bar[] quiet = VolumeBars(pivots, 0, 0, 0);

        Pattern withPeak = ImpulseScanner.Select(peak, pivots).Primary!;
        Pattern without = ImpulseScanner.Select(quiet, pivots).Primary!;

        Assert.Contains(withPeak.Fibs, fib => fib.Name == "Wave 3 volume");
        Assert.DoesNotContain(without.Fibs, fib => fib.Name == "Wave 3 volume");
        Assert.True(withPeak.NormalizedScore > without.NormalizedScore);
    }

    [Fact]
    public void Wave5_momentum_divergence_scores()
    {
        Swing[] diverging = Pivots(
            (0, 100, SwingKind.Low),
            (4, 120, SwingKind.High),
            (8, 110, SwingKind.Low),
            (12, 170, SwingKind.High),
            (16, 155, SwingKind.Low),
            (20, 175, SwingKind.High));
        Swing[] steep = Pivots(
            (0, 100, SwingKind.Low),
            (4, 120, SwingKind.High),
            (8, 110, SwingKind.Low),
            (12, 140, SwingKind.High),
            (16, 125, SwingKind.Low),
            (20, 190, SwingKind.High));
        Pattern slow = ImpulseScanner.Select(Closes(diverging), diverging).Primary!;
        Pattern fast = ImpulseScanner.Select(Closes(steep), steep).Primary!;

        Assert.Contains(slow.Fibs, fib => fib.Name == "Wave 5 momentum" && fib.Deviation == 0);
        Assert.Contains(fast.Fibs, fib => fib.Name == "Wave 5 momentum" && fib.Deviation == 1);
    }

    [Fact]
    public void Right_look_penalty_has_a_cap()
    {
        double modest = GuidelineMath.RightLook([10, 20, 30, 90, 1000]);
        double capped = GuidelineMath.RightLook([10, 100, 15], 80);
        Swing[] pivots = Pivots(
            (0, 100, SwingKind.Low),
            (1, 110, SwingKind.High),
            (2, 105, SwingKind.Low),
            (3, 205, SwingKind.High),
            (4, 125, SwingKind.Low),
            (5, 140, SwingKind.High));
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, pivots);
        ScoredImpulse scored = Score(pivots);

        Assert.True(modest > 0);
        Assert.True(modest < Weights.RightLookPenalty);
        Assert.Equal(Weights.RightLookPenalty, capped);
        Assert.Equal(0, GuidelineMath.RightLook([20, 50, 30]));
        Assert.True(inspection.IsValid);
        Assert.Equal(Weights.RightLookPenalty, GuidelineMath.RightLook(
            [inspection.Wave1, inspection.Wave3, inspection.Wave5],
            inspection.Wave2Retrace * inspection.Wave1,
            inspection.Wave4Retrace * inspection.Wave3));
        Assert.Equal(
            GuidelineMath.DeepWave4(inspection.Wave4Retrace) + (inspection.Truncated ? Weights.TruncationPenalty : 0) + Weights.RightLookPenalty,
            scored.Penalty);

        (int Bar, double Price, SwingKind Kind)[] longB =
        [
            (0, 100, SwingKind.Low),
            (1, 110, SwingKind.High),
            (2, 70, SwingKind.Low),
            (3, 85, SwingKind.High),
        ];
        Pattern flat = CorrectiveScanner.Find(Bars(longB), Swings(longB), 5)
            .Single(pattern => pattern.Family == PatternFamily.RunningFlat);
        Assert.InRange(flat.GuidelinePenalty, 5, 6);
        Assert.True(flat.GuidelinePenalty < Weights.RightLookPenalty);
    }

    [Fact]
    public void Fourth_wave_inside_prior_fourth_scores()
    {
        Pattern parent = ImpulseScanner.Select(Bars(Clean()), Swings(Clean())).Primary!;
        Pattern lesser = parent with { Pivots = parent.Pivots };
        Pattern inside = parent with { Children = [Child(), Child(), lesser, Child(), Child()] };
        Pattern outside = inside with
        {
            Pivots = parent.Pivots.Select((pivot, index) => index == 4 ? pivot with { Price = 200 } : pivot).ToArray(),
        };

        Pattern scoredInside = GuidelinePass.Apply([inside], 0.01, 0).Single();
        Pattern scoredOutside = GuidelinePass.Apply([outside], 0.01, 0).Single();

        Assert.Contains(scoredInside.Fibs, fib => fib.Name == "Prior fourth" && fib.Deviation == 0);
        Assert.True(scoredInside.NormalizedScore > scoredOutside.NormalizedScore);
    }

    [Fact]
    public void Extended_fifth_retrace_reaches_wave2_span()
    {
        Pattern impulse = ImpulseScanner.Select(Bars(ExtendedFifth()), Swings(ExtendedFifth())).Primary!;
        Pattern reaches = ZigzagAfter(impulse, 100, 140, 110);
        Pattern misses = ZigzagAfter(impulse, 150, 170, 155);
        List<Pattern> applied = GuidelinePass.Apply([impulse, reaches, misses], 0.01, 0);

        Assert.Contains(applied, pattern => pattern.Fibs.Any(fib => fib.Name == "Extended fifth retrace"));
        Assert.True(applied[1].NormalizedScore > applied[2].NormalizedScore);

        Pattern retraced = applied[1];
        Pattern strippedRetrace = GuidelinePass.WithoutPassDecorations(retraced);
        Assert.Contains(strippedRetrace.Fibs, fib => fib.Name == "Extended fifth retrace");
        List<Pattern> pairAgain = GuidelinePass.Apply(
            [GuidelinePass.WithoutPassDecorations(applied[0]), strippedRetrace],
            0.01,
            0);
        Assert.Equal(1, pairAgain[1].Fibs.Count(fib => fib.Name == "Extended fifth retrace"));
        Assert.Equal(retraced.NormalizedScore, pairAgain[1].NormalizedScore);
        Assert.Equal(retraced.GuidelineDenominator, pairAgain[1].GuidelineDenominator);
    }

    [Fact]
    public void Guideline_pass_decorations_reverse_to_the_same_score()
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
        CountSet nested = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(nested.Primary);
        Assert.Equal(PatternFamily.Impulse, nested.Primary.Family);
        Assert.Contains(nested.Primary.Fibs, fib => fib.Name == "Alternation of mode" && fib.ActualRatio == 0);

        Pattern restored = GuidelinePass.Apply([GuidelinePass.WithoutPassDecorations(nested.Primary)], 0.01, 0).Single();
        Assert.Equal(nested.Primary.Score, restored.Score);
        Assert.Equal(nested.Primary.NormalizedScore, restored.NormalizedScore);
        Assert.Equal(nested.Primary.GuidelineDenominator, restored.GuidelineDenominator);
        Assert.Equal(
            nested.Primary.Fibs.Count(fib => fib.Name == "Fib cluster"),
            restored.Fibs.Count(fib => fib.Name == "Fib cluster"));
        Assert.Equal(1, restored.Fibs.Count(fib => fib.Name == "Alternation of mode"));
        Assert.Equal(
            nested.Primary.Fibs.Count(fib => fib.Name == "Prior fourth"),
            restored.Fibs.Count(fib => fib.Name == "Prior fourth"));
    }

    [Fact]
    public void Expanded_flat_b_fib_is_evidence()
    {
        Pattern flat = CorrectiveScanner.Find(Bars(Flat()), Swings(Flat()), 5)
            .Single(pattern => pattern.Family == PatternFamily.ExpandedFlat);

        Assert.Contains(flat.Fibs, fib => fib.Name == "B of A" && fib.ExpectedRatio == 1.236 && Math.Abs(fib.LevelPrice - 90.56) < 0.01);
        Assert.Contains(flat.Fibs, fib => fib.Name == "B of A" && fib.ExpectedRatio == 1.382 && Math.Abs(fib.LevelPrice - 84.72) < 0.01);
    }

    [Fact]
    public void Double_zigzag_y_relates_to_w()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 140, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 150, SwingKind.High),
            (4, 130, SwingKind.Low),
            (5, 170, SwingKind.High),
            (6, 150, SwingKind.Low),
            (7, 180, SwingKind.High),
        ];
        Pattern count = CorrectiveScanner.Find(Bars(raw), Swings(raw), 5)
            .First(pattern => pattern.Family == PatternFamily.DoubleZigzag);

        Assert.Contains(count.Fibs, fib => fib.Name == "Y of W" && fib.ExpectedRatio == 0.618);
        Assert.Contains(count.Fibs, fib => fib.Name == "Y of W" && fib.ExpectedRatio == 1);
    }

    [Fact]
    public void Corrective_mode_alternation_scores()
    {
        Pattern flat = CorrectiveScanner.Find(Bars(Flat()), Swings(Flat()), 5)
            .Single(pattern => pattern.Family == PatternFamily.ExpandedFlat);
        Pattern zigzag = CorrectiveScanner.Find(Bars(SampleZigzag()), Swings(SampleZigzag()), 5)
            .Single(pattern => pattern.Family == PatternFamily.Zigzag);
        Pattern nestedA = flat with { Children = [zigzag] };
        Pattern nestedB = zigzag with { Children = [flat] };
        Pattern nestedFlat = flat with { Children = [nestedA, nestedB, zigzag] };
        Pattern same = flat with { Children = [nestedA, nestedA, zigzag] };
        Pattern mixed = GuidelinePass.Apply([nestedFlat], 0.01, 0).Single();
        Pattern unmixed = GuidelinePass.Apply([same], 0.01, 0).Single();

        Assert.True(mixed.NormalizedScore > unmixed.NormalizedScore);
        Assert.Contains(mixed.Fibs, fib => fib.Name == "Corrective alternation");
    }

    private static ScoredImpulse Score(Swing[] pivots) =>
        ImpulseScorer.Score(WaveDirection.Bullish, pivots, Impulse.Inspect(WaveDirection.Bullish, pivots));

    private static Pattern DoubleThree(params (int Bar, double Price, SwingKind Kind)[] raw)
    {
        Pattern? count = TriangleScanner.Find(Swings(raw), 5, CorrectiveScanner.Find(Bars(raw), Swings(raw), 5))
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.DoubleThree);
        Assert.NotNull(count);
        return count;
    }

    private static Pattern[] Children(Pattern impulse, bool sideways)
    {
        Pattern zigzag = CorrectiveScanner.Find(Bars(SampleZigzag()), Swings(SampleZigzag()), 5).Single(pattern => pattern.Family == PatternFamily.Zigzag);
        Pattern flat = CorrectiveScanner.Find(Bars(Flat()), Swings(Flat()), 5).Single(pattern => pattern.Family == PatternFamily.ExpandedFlat);
        Pattern second = sideways ? flat : zigzag;
        return [zigzag, second, impulse, zigzag, zigzag];
    }

    private static Pattern Child() =>
        CorrectiveScanner.Find(Bars(SampleZigzag()), Swings(SampleZigzag()), 5).Single(pattern => pattern.Family == PatternFamily.Zigzag);

    private static Pattern ZigzagAfter(Pattern impulse, double a, double b, double c)
    {
        Pattern template = CorrectiveScanner.Find(Bars(SampleZigzag()), Swings(SampleZigzag()), 5)
            .Single(pattern => pattern.Family == PatternFamily.Zigzag);
        Swing end = impulse.End;
        Swing[] pivots =
        [
            end,
            end with { Sequence = end.Sequence + 1, BarIndex = end.BarIndex + 1, Price = a },
            end with { Sequence = end.Sequence + 2, BarIndex = end.BarIndex + 2, Price = b },
            end with { Sequence = end.Sequence + 3, BarIndex = end.BarIndex + 3, Price = c },
        ];
        return template with
        {
            Direction = WaveDirection.Bearish,
            Pivots = pivots,
            Score = 40,
            NormalizedScore = 40,
            GuidelineDenominator = 45,
        };
    }

    private static (int Bar, double Price, SwingKind Kind)[] ExtendedFifth() =>
    [
        (0, 100, SwingKind.Low),
        (1, 120, SwingKind.High),
        (2, 112, SwingKind.Low),
        (3, 140, SwingKind.High),
        (4, 130, SwingKind.Low),
        (5, 180, SwingKind.High),
    ];

    private static (int Bar, double Price, SwingKind Kind)[] Flat() =>
    [
        (0, 100, SwingKind.Low),
        (1, 140, SwingKind.High),
        (2, 90, SwingKind.Low),
        (3, 150, SwingKind.High),
    ];

    private static (int Bar, double Price, SwingKind Kind)[] SampleZigzag() =>
    [
        (0, 100, SwingKind.Low),
        (1, 140, SwingKind.High),
        (2, 120, SwingKind.Low),
        (3, 160, SwingKind.High),
    ];

    private static (int Bar, double Price, SwingKind Kind)[] Clean() =>
    [
        (0, 100, SwingKind.Low),
        (1, 120, SwingKind.High),
        (2, 110, SwingKind.Low),
        (3, 160, SwingKind.High),
        (4, 145, SwingKind.Low),
        (5, 175, SwingKind.High),
    ];

    private static Swing[] Pivots(params (int Bar, double Price, SwingKind Kind)[] pivots) => Swings(pivots);

    private static Swing[] Swings(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select((pivot, index) => new Swing(index, pivot.Bar, DateTime.UnixEpoch.AddMinutes(pivot.Bar), pivot.Price, pivot.Kind, false)).ToArray();

    private static Bar[] Bars(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw)
    {
        int last = raw.Max(pivot => pivot.Bar);
        var bars = new Bar[last + 1];
        for (int i = 0; i <= last; i++)
            bars[i] = Bar.Point(i, raw.Last(pivot => pivot.Bar <= i).Price);
        return bars;
    }

    private static Bar[] VolumeBars(Swing[] pivots, double wave1, double wave3, double wave5)
    {
        Bar[] bars = Bars(pivots.Select(pivot => (pivot.BarIndex, pivot.Price, pivot.Kind)).ToArray());
        bars[pivots[1].BarIndex] = WithVolume(bars[pivots[1].BarIndex], wave1);
        bars[pivots[3].BarIndex] = WithVolume(bars[pivots[3].BarIndex], wave3);
        bars[pivots[5].BarIndex] = WithVolume(bars[pivots[5].BarIndex], wave5);
        return bars;
    }

    private static Bar WithVolume(Bar bar, double volume) =>
        new(bar.Index, bar.TimeUtc, bar.Open, bar.High, bar.Low, bar.Close, volume);

    private static Bar[] Closes(Swing[] pivots)
    {
        return Bars(pivots.Select(pivot => (pivot.BarIndex, pivot.Price, pivot.Kind)).ToArray());
    }
}
