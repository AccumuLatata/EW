using Xunit;

namespace ElliottWave.Tests;

public class ZigZagTests
{
    [Fact]
    public void Confirms_pivots_when_the_reversal_is_reached()
    {
        Bar[] bars = Points(0, 10, 4, 14, 8);

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, reversal: 5);

        Assert.Equal(
            [(SwingKind.Low, 0d), (SwingKind.High, 10d), (SwingKind.Low, 4d), (SwingKind.High, 14d), (SwingKind.Low, 8d)],
            swings.Select(swing => (swing.Kind, swing.Price)).ToArray());
        Assert.True(swings[^1].IsDeveloping);
        Assert.False(swings[0].IsDeveloping);
    }

    [Fact]
    public void Ignores_a_probe_that_does_not_reverse()
    {
        Bar[] bars = Points(0, 10, 7, 12, 6);

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, reversal: 5);

        Assert.Equal(
            [(SwingKind.Low, 0d), (SwingKind.High, 12d), (SwingKind.Low, 6d)],
            swings.Select(swing => (swing.Kind, swing.Price)).ToArray());
    }

    [Fact]
    public void Anchors_the_origin_on_the_extreme_before_the_first_reversal()
    {
        Bar[] bars = Points(5, 4, 3, 10);

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, reversal: 5);

        Assert.Equal((SwingKind.Low, 3d), (swings[0].Kind, swings[0].Price));
        Assert.Equal(2, swings[0].BarIndex);
    }

    [Fact]
    public void Anchors_a_bearish_origin_on_the_highest_high()
    {
        Bar[] bars = Points(100, 110, 70);

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, reversal: 20);

        Assert.Equal((SwingKind.High, 110d), (swings[0].Kind, swings[0].Price));
        Assert.Equal(1, swings[0].BarIndex);
    }

    [Fact]
    public void Flat_bars_do_not_throw_when_the_reversal_is_zero()
    {
        Bar[] bars =
        [
            Bar.Point(0, 10),
            Bar.Point(1, 10),
            Bar.Point(2, 40),
        ];

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, length: 14, multiple: 1.5));

        Assert.NotEmpty(swings);
    }

    [Fact]
    public void Keeps_alternating_after_a_bar_that_extends_and_reverses()
    {
        Bar[] bars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 130),
            Bar.Point(2, 115),
            Bar.Point(3, 170),
            new(4, DateTime.UnixEpoch.AddMinutes(4), 170, 180, 160, 165, 0),
            Bar.Point(5, 175),
            Bar.Point(6, 150),
            Bar.Point(7, 210),
        ];

        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, reversal: 10);

        for (int i = 1; i < swings.Count; i++)
            Assert.NotEqual(swings[i - 1].Kind, swings[i].Kind);
        Assert.NotNull(ImpulseScanner.Select(bars, swings, maxSwingStep: 5).Primary);
    }

    private static Bar[] Points(params double[] prices) =>
        prices.Select((price, index) => Bar.Point(index, price)).ToArray();
}

public class ImpulseRuleTests
{
    [Fact]
    public void Accepts_a_bull_impulse_and_a_mirrored_bear_impulse()
    {
        Swing[] bull = Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High));

        ImpulseInspection bullish = Impulse.Inspect(WaveDirection.Bullish, bull);
        Assert.True(bullish.IsValid);
        Assert.False(bullish.Truncated);

        Swing[] bear = Six(
            (0, 175, SwingKind.High),
            (1, 155, SwingKind.Low),
            (2, 165, SwingKind.High),
            (3, 115, SwingKind.Low),
            (4, 130, SwingKind.High),
            (5, 100, SwingKind.Low));
        Assert.True(Impulse.Inspect(WaveDirection.Bearish, bear).IsValid);
    }

    [Fact]
    public void Rejects_wave_2_through_the_origin_wave_3_shortest_and_wave_4_overlap()
    {
        Assert.False(Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High))).IsValid);

        Assert.False(Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 125, SwingKind.High),
            (4, 122, SwingKind.Low),
            (5, 150, SwingKind.High))).IsValid);

        Assert.False(Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 115, SwingKind.Low),
            (5, 175, SwingKind.High))).IsValid);
    }

    [Fact]
    public void Keeps_a_truncated_fifth_when_the_hard_rules_hold()
    {
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 110, SwingKind.High),
            (2, 104, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 130, SwingKind.Low),
            (5, 136, SwingKind.High)));

        Assert.True(inspection.IsValid);
        Assert.True(inspection.Truncated);
    }

    [Fact]
    public void Rejects_wave_3_when_it_is_shortest_in_percent_even_if_price_length_is_not()
    {
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 10, SwingKind.Low),
            (1, 20, SwingKind.High),
            (2, 18, SwingKind.Low),
            (3, 30, SwingKind.High),
            (4, 28, SwingKind.Low),
            (5, 50, SwingKind.High)));

        Assert.False(inspection.IsValid);
        Assert.Contains(inspection.Rules, rule => rule.Rule.Contains("shortest", StringComparison.Ordinal) && !rule.Passed);
    }

    private static Swing[] Six(params (int Bar, double Price, SwingKind Kind)[] pivots) =>
        pivots.Select((pivot, index) => new Swing(
            index,
            pivot.Bar,
            DateTime.UnixEpoch.AddMinutes(pivot.Bar),
            pivot.Price,
            pivot.Kind,
            false)).ToArray();
}

public class ScannerTests
{
    [Fact]
    public void Groups_an_extended_wave_3_and_keeps_a_different_alternate()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 125, SwingKind.High),
            (4, 118, SwingKind.Low),
            (5, 160, SwingKind.High),
            (6, 145, SwingKind.Low),
            (7, 175, SwingKind.High),
        ];
        Swing[] swings = raw.Select((pivot, index) => new Swing(
            index, pivot.Bar, DateTime.UnixEpoch.AddMinutes(pivot.Bar), pivot.Price, pivot.Kind, index == raw.Length - 1)).ToArray();
        Bar[] bars = raw.Select(pivot => Bar.Point(pivot.Bar, pivot.Price)).ToArray();

        CountSet selection = ImpulseScanner.Select(bars, swings);

        Assert.NotNull(selection.Primary);
        Assert.NotNull(selection.Alternate);
        Assert.Equal(7, selection.Primary.End.BarIndex);
        Assert.Equal(7, selection.Alternate.End.BarIndex);
        Assert.False(selection.Primary.SamePivots(selection.Alternate));
        Assert.True(selection.Primary.Score >= selection.Alternate.Score);
        int[] naive = [0, 1, 2, 3, 4, 5];
        Assert.False(naive.SequenceEqual(selection.Primary.Pivots.Select(pivot => pivot.BarIndex)));
        Assert.False(naive.SequenceEqual(selection.Alternate!.Pivots.Select(pivot => pivot.BarIndex)));
    }

    [Fact]
    public void Finds_a_bearish_impulse()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 175, SwingKind.High),
            (1, 155, SwingKind.Low),
            (2, 165, SwingKind.High),
            (3, 115, SwingKind.Low),
            (4, 130, SwingKind.High),
            (5, 100, SwingKind.Low),
        ];
        Swing[] swings = raw.Select((pivot, index) => new Swing(
            index, pivot.Bar, DateTime.UnixEpoch.AddMinutes(pivot.Bar), pivot.Price, pivot.Kind, false)).ToArray();
        Bar[] bars = raw.Select(pivot => Bar.Point(pivot.Bar, pivot.Price)).ToArray();

        CountSet selection = ImpulseScanner.Select(bars, swings);

        Assert.NotNull(selection.Primary);
        Assert.Equal(WaveDirection.Bearish, selection.Primary.Direction);
        Assert.False(selection.Primary.Truncated);
        Assert.Equal(175, selection.Primary.Origin.Price);
        Assert.Equal(100, selection.Primary.End.Price);
    }

    [Fact]
    public void Analyzer_reads_a_clean_impulse_from_bars()
    {
        double[] prices = [100, 120, 110, 160, 145, 175];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();

        CountSet selection = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.4, 50, 5, 1));

        Assert.NotNull(selection.Primary);
        Assert.Equal(PatternFamily.Impulse, selection.Primary.Family);
        Assert.Equal(WaveDirection.Bullish, selection.Primary.Direction);
        Assert.Equal(5, selection.Primary.End.BarIndex);
        Assert.Equal(PatternFamily.Zigzag, selection.Alternate!.Family);
        Assert.Equal(5, selection.Alternate.End.BarIndex);
    }

    [Fact]
    public void Rejects_an_impulse_whose_wick_overlaps_wave_1()
    {
        Swing[] swings =
        [
            SwingAt(0, 0, 100, SwingKind.Low),
            SwingAt(1, 1, 120, SwingKind.High),
            SwingAt(2, 2, 110, SwingKind.Low),
            SwingAt(3, 3, 160, SwingKind.High),
            SwingAt(4, 5, 130, SwingKind.Low),
            SwingAt(5, 6, 175, SwingKind.High),
        ];
        Bar[] bars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            new(4, DateTime.UnixEpoch.AddMinutes(4), 150, 150, 119, 140, 0),
            Bar.Point(5, 130),
            Bar.Point(6, 175),
        ];

        CountSet selection = ImpulseScanner.Select(bars, swings);

        Assert.Null(selection.Primary);
    }

    [Fact]
    public void Rejects_a_leg_whose_interior_trades_through_its_start()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 150, SwingKind.High),
            (4, 140, SwingKind.Low),
            (5, 165, SwingKind.High),
            (6, 130, SwingKind.Low),
            (7, 180, SwingKind.High),
        ];
        Swing[] swings = raw.Select((pivot, index) => new Swing(
            index, pivot.Bar, DateTime.UnixEpoch.AddMinutes(pivot.Bar), pivot.Price, pivot.Kind, false)).ToArray();
        Bar[] bars = raw.Select(pivot => Bar.Point(pivot.Bar, pivot.Price)).ToArray();

        CountSet selection = ImpulseScanner.Select(bars, swings);
        int[] broken = [0, 1, 2, 3, 4, 7];

        Assert.NotNull(selection.Primary);
        Assert.False(broken.SequenceEqual(selection.Primary.Pivots.Select(pivot => pivot.BarIndex)));
        Assert.False(selection.Alternate is not null && broken.SequenceEqual(selection.Alternate.Pivots.Select(pivot => pivot.BarIndex)));
    }

    [Fact]
    public void Allows_a_wave_1_bar_to_touch_the_origin_when_wave_2_holds()
    {
        Swing[] swings = CleanImpulse();
        Bar[] bars = swings.Select(pivot => Bar.Point(pivot.BarIndex, pivot.Price)).ToArray();
        bars[1] = new(1, DateTime.UnixEpoch.AddMinutes(1), 120, 120, 100, 120, 0);

        CountSet selection = ImpulseScanner.Select(bars, swings);

        Assert.NotNull(selection.Primary);
    }

    [Fact]
    public void Rejects_a_wave_5_wick_through_the_origin()
    {
        Swing[] swings = CleanImpulse();
        Bar[] bars = swings.Select(pivot => Bar.Point(pivot.BarIndex, pivot.Price)).ToArray();
        bars[5] = new(5, DateTime.UnixEpoch.AddMinutes(5), 175, 175, 99, 175, 0);

        CountSet selection = ImpulseScanner.Select(bars, swings);

        Assert.Null(selection.Primary);
    }

    private static Swing[] CleanImpulse() =>
    [
        SwingAt(0, 0, 100, SwingKind.Low),
        SwingAt(1, 1, 120, SwingKind.High),
        SwingAt(2, 2, 110, SwingKind.Low),
        SwingAt(3, 3, 160, SwingKind.High),
        SwingAt(4, 4, 145, SwingKind.Low),
        SwingAt(5, 5, 175, SwingKind.High),
    ];

    private static Swing SwingAt(int sequence, int bar, double price, SwingKind kind) =>
        new(sequence, bar, DateTime.UnixEpoch.AddMinutes(bar), price, kind, false);
}

public class SceneTests
{
    [Fact]
    public void Draws_fibs_and_channels_only_when_asked()
    {
        Swing[] pivots =
        [
            SwingAt(0, 100, SwingKind.Low),
            SwingAt(1, 120, SwingKind.High),
            SwingAt(2, 110, SwingKind.Low),
            SwingAt(3, 160, SwingKind.High),
            SwingAt(4, 145, SwingKind.Low),
            SwingAt(5, 175, SwingKind.High),
        ];
        Bar[] bars = pivots.Select(pivot => Bar.Point(pivot.BarIndex, pivot.Price)).ToArray();
        Pattern count = ImpulseScanner.Select(bars, pivots).Primary!;

        ChartScene plain = SceneBuilder.Build(count, SceneOptions.LabelsOnly);
        ChartScene evidence = SceneBuilder.Build(count, new SceneOptions(true, true, true));

        Assert.Equal(["(1)", "(2)", "(3)", "(4)", "(5)"], plain.Labels.Select(label => label.Text).ToArray());
        Assert.DoesNotContain(plain.Lines, line => line.Kind is StrokeKind.Fibonacci or StrokeKind.Channel);
        Assert.Contains(plain.Lines, line => line.Kind == StrokeKind.Invalidation);
        Assert.Contains(evidence.Lines, line => line.Kind == StrokeKind.Fibonacci);
        Assert.Contains(evidence.Lines, line => line.Kind == StrokeKind.Channel);
        Assert.Contains("guideline score", evidence.Reasoning, StringComparison.Ordinal);
        Assert.Contains("Invalidation 100", evidence.Reasoning, StringComparison.Ordinal);
        Assert.Null(plain.Reasoning);
    }

    [Fact]
    public void Says_when_the_alternate_does_not_exist()
    {
        ChartScene scene = SceneBuilder.Build(null, new SceneOptions(false, false, true), "No diverse alternate in this window.");

        Assert.Equal("No diverse alternate in this window.", scene.Reasoning);
        Assert.Empty(scene.Lines);
    }

    private static Swing SwingAt(int bar, double price, SwingKind kind) =>
        new(bar, bar, DateTime.UnixEpoch.AddMinutes(bar), price, kind, false);
}

public class CatalogImpulseTests
{
    [Fact]
    public void Valid_impulse_is_one_node_with_no_children()
    {
        Pattern? count = ImpulseScanner.Select(Bars(Clean()), Swings(Clean())).Primary;

        Assert.NotNull(count);
        Assert.Equal(PatternFamily.Impulse, count.Family);
        Assert.Empty(count.Children);
        Assert.Equal(PatternPhase.Complete, count.Phase);
        Assert.InRange(count.NormalizedScore, 0, 100);
        Assert.Equal(175, count.GuidelineDenominator);
        Assert.Equal(0, count.GuidelinePenalty);
        Assert.Equal(100 * count.Score / count.GuidelineDenominator, count.NormalizedScore, precision: 1);
    }

    [Fact]
    public void Wave2_through_the_origin_is_invalid()
    {
        Swing[] swings = Swings(Clean());
        Bar[] bars = Bars(Clean());
        bars[2] = new Bar(2, DateTime.UnixEpoch.AddMinutes(2), 110, 110, 100, 110, 0);

        Assert.Null(ImpulseScanner.Select(bars, swings).Primary);
    }

    [Fact]
    public void Wave3_tie_for_shortest_price_is_invalid()
    {
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 130, SwingKind.High),
            (4, 121, SwingKind.Low),
            (5, 151, SwingKind.High)));

        Assert.False(inspection.IsValid);
        Assert.Contains(inspection.Rules, rule => rule.Rule.Contains("shortest", StringComparison.Ordinal) && !rule.Passed);
    }

    [Fact]
    public void Wave3_shortest_in_percent_is_invalid()
    {
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 10, SwingKind.Low),
            (1, 20, SwingKind.High),
            (2, 18, SwingKind.Low),
            (3, 30, SwingKind.High),
            (4, 28, SwingKind.Low),
            (5, 50, SwingKind.High)));

        Assert.False(inspection.IsValid);
        Assert.Contains(inspection.Rules, rule => rule.Rule.Contains("shortest", StringComparison.Ordinal) && !rule.Passed);
    }

    [Fact]
    public void Wave4_wick_into_wave1_is_invalid()
    {
        Swing[] swings = Swings(
        [
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (5, 130, SwingKind.Low),
            (6, 175, SwingKind.High),
        ]);
        Bar[] bars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            new(4, DateTime.UnixEpoch.AddMinutes(4), 150, 150, 119, 140, 0),
            Bar.Point(5, 130),
            Bar.Point(6, 175),
        ];

        Assert.Null(ImpulseScanner.Select(bars, swings).Primary);
    }

    [Fact]
    public void Wave3_must_exceed_wave1()
    {
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 125, SwingKind.High),
            (4, 132, SwingKind.Low),
            (5, 160, SwingKind.High)));

        Assert.False(inspection.IsValid);
        Assert.Contains(inspection.Rules, rule => rule.Rule.Contains("exceed", StringComparison.Ordinal) && !rule.Passed);
    }

    [Fact]
    public void Truncated_fifth_remains_valid()
    {
        ImpulseInspection inspection = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 110, SwingKind.High),
            (2, 104, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 130, SwingKind.Low),
            (5, 136, SwingKind.High)));

        Assert.True(inspection.IsValid);
        Assert.True(inspection.Truncated);
    }

    [Fact]
    public void Pivot_sequence_alternates()
    {
        ImpulseInspection repeated = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.Low),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));
        ImpulseInspection sameBar = Impulse.Inspect(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (1, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High)));

        Assert.False(repeated.IsValid);
        Assert.False(sameBar.IsValid);
    }

    [Fact]
    public void Swing_step_is_clamped_to_the_catalog_range()
    {
        Assert.Equal(11, new AnalysisRequest(14, 1.5, 400, 20).ClampedSwingStep);
        Assert.Equal(1, new AnalysisRequest(14, 1.5, 400, 0).ClampedSwingStep);
    }

    private static (int Bar, double Price, SwingKind Kind)[] Clean() =>
    [
        (0, 100, SwingKind.Low),
        (1, 120, SwingKind.High),
        (2, 110, SwingKind.Low),
        (3, 160, SwingKind.High),
        (4, 145, SwingKind.Low),
        (5, 175, SwingKind.High),
    ];

    private static Swing[] Swings(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select((pivot, index) => new Swing(
            index,
            pivot.Bar,
            DateTime.UnixEpoch.AddMinutes(pivot.Bar),
            pivot.Price,
            pivot.Kind,
            false)).ToArray();

    private static Bar[] Bars(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select(pivot => Bar.Point(pivot.Bar, pivot.Price)).ToArray();

    private static Swing[] Six(params (int Bar, double Price, SwingKind Kind)[] pivots) => Swings(pivots);
}

public class CatalogCorrectiveTests
{
    [Fact]
    public void Zigzag_b_beyond_the_origin_is_invalid()
    {
        Assert.Contains(Corrective.Monowaves(WaveDirection.Bullish, Four(
            (0, 100, SwingKind.Low),
            (1, 140, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 160, SwingKind.High))), pattern => pattern.Family == PatternFamily.Zigzag);

        Assert.DoesNotContain(Corrective.Monowaves(WaveDirection.Bullish, Four(
            (0, 100, SwingKind.Low),
            (1, 140, SwingKind.High),
            (2, 99, SwingKind.Low),
            (3, 160, SwingKind.High))), pattern => pattern.Family == PatternFamily.Zigzag);

        Assert.Contains(Corrective.Monowaves(WaveDirection.Bearish, Four(
            (0, 160, SwingKind.High),
            (1, 120, SwingKind.Low),
            (2, 160, SwingKind.High),
            (3, 100, SwingKind.Low))), pattern => pattern.Family == PatternFamily.Zigzag);
        Assert.DoesNotContain(Corrective.Monowaves(WaveDirection.Bearish, Four(
            (0, 160, SwingKind.High),
            (1, 120, SwingKind.Low),
            (2, 161, SwingKind.High),
            (3, 100, SwingKind.Low))), pattern => pattern.Family == PatternFamily.Zigzag);
    }

    [Fact]
    public void Zigzag_c_beyond_a_scores_higher()
    {
        Pattern beyond = Only(PatternFamily.Zigzag, 100, 150, 120, 170);
        Pattern shortC = Only(PatternFamily.Zigzag, 100, 150, 120, 140);

        Assert.True(beyond.NormalizedScore > shortC.NormalizedScore);
    }

    [Fact]
    public void Double_zigzag_is_wxy()
    {
        Pattern? count = CorrectiveScanner.Find(Bars(Chain()), Swings(Chain()), 5)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.DoubleZigzag && pattern.End.Price == 160);

        Assert.NotNull(count);
        Swing[] shifted = Swings(Chain()).Select(swing => swing with { Sequence = swing.Sequence + 100 }).ToArray();
        Assert.Contains(
            CorrectiveScanner.Find(Bars(Chain()), shifted, 5),
            pattern => pattern.Family == PatternFamily.DoubleZigzag && pattern.End.Price == 160);
        ChartScene scene = SceneBuilder.Build(count, SceneOptions.LabelsOnly);
        Assert.Contains(scene.Labels, label => label.Text == "(W)");
        Assert.Contains(scene.Labels, label => label.Text == "(X)");
        Assert.Contains(scene.Labels, label => label.Text == "(Y)");
    }

    [Fact]
    public void Triple_zigzag_is_wxyxz()
    {
        Pattern? count = CorrectiveScanner.Find(Bars(Chain(true)), Swings(Chain(true)), 5)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.TripleZigzag && pattern.End.Price == 180);

        Assert.NotNull(count);
        ChartScene scene = SceneBuilder.Build(count, SceneOptions.LabelsOnly);
        Assert.Equal(2, scene.Labels.Count(label => label.Text == "(X)"));
        Assert.Contains(scene.Labels, label => label.Text == "(Z)");
    }

    [Fact]
    public void Zigzag_x_holds_the_origin_of_w()
    {
        (int Bar, double Price, SwingKind Kind)[] touch = Chain();
        touch[4] = (4, 100, SwingKind.Low);
        Assert.Contains(
            CorrectiveScanner.Find(Bars(touch), Swings(touch), 5),
            pattern => pattern.Direction == WaveDirection.Bullish && pattern.Family == PatternFamily.DoubleZigzag);

        (int Bar, double Price, SwingKind Kind)[] broken = Chain();
        broken[4] = (4, 99, SwingKind.Low);

        Assert.DoesNotContain(
            CorrectiveScanner.Find(Bars(broken), Swings(broken), 5),
            pattern => pattern.Direction == WaveDirection.Bullish
                && pattern.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag);
    }

    [Fact]
    public void Flat_b_retraces_at_least_90_percent()
    {
        IReadOnlyList<Pattern> shallow = Shapes(100, 200, 111, 210);
        Assert.Contains(shallow, pattern => pattern.Family == PatternFamily.Zigzag);
        Assert.DoesNotContain(shallow, pattern => pattern.Family != PatternFamily.Zigzag);

        IReadOnlyList<Pattern> both = Shapes(100, 200, 110, 210);
        CountSet ranked = PatternRank.Choose(both);
        Assert.NotNull(ranked.Primary);
        Assert.NotNull(ranked.Alternate);
        Assert.NotEqual(ranked.Primary.Family, ranked.Alternate!.Family);
    }

    [Fact]
    public void Regular_flat_shape()
    {
        Pattern flat = Shapes(100, 200, 110, 190).Single(pattern => pattern.Family == PatternFamily.RegularFlat);

        Assert.Equal("regular flat", Family(flat));
        Assert.Contains(Shapes(100, 200, 110, 190), pattern => pattern.Family == PatternFamily.Zigzag);
    }

    [Fact]
    public void Expanded_flat_shape()
    {
        Assert.Equal(PatternFamily.ExpandedFlat, Shapes(100, 200, 90, 200).Single(pattern => pattern.Family != PatternFamily.Zigzag).Family);
        Assert.Equal(PatternFamily.ExpandedFlat, Shapes(100, 200, 90, 220).Single().Family);
        Assert.DoesNotContain(Shapes(100, 200, 90, 220), pattern => pattern.Family == PatternFamily.Zigzag);
    }

    [Fact]
    public void Running_flat_shape()
    {
        Assert.Equal(PatternFamily.RunningFlat, Shapes(100, 200, 90, 199).Single().Family);
        Assert.DoesNotContain(Shapes(100, 200, 90, 200), pattern => pattern.Family == PatternFamily.RunningFlat);
    }

    [Fact]
    public void Zigzag_channel_is_evidence()
    {
        Pattern zigzag = Only(PatternFamily.Zigzag, 100, 150, 125, 175);

        Assert.NotEmpty(zigzag.Channels);
        Assert.Contains(zigzag.Channels, channel => channel.Name == "Corrective channel");
    }

    [Fact]
    public void Zigzag_c_fib_is_evidence()
    {
        Pattern zigzag = Only(PatternFamily.Zigzag, 100, 150, 125, 175);

        Assert.Contains(zigzag.Fibs, fib => fib.Name == "C of A" && fib.ExpectedRatio == 0.618);
        Assert.Contains(zigzag.Fibs, fib => fib.Name == "C of A" && fib.ExpectedRatio == 1);
        Assert.Contains(zigzag.Fibs, fib => fib.Name == "C of A" && fib.ExpectedRatio == 1.618);
    }

    [Fact]
    public void Flat_c_fib_is_evidence()
    {
        Pattern flat = Shapes(100, 200, 110, 210).Single(pattern => pattern.Family == PatternFamily.RegularFlat);

        Assert.Contains(flat.Fibs, fib => fib.Name == "C of A" && fib.ExpectedRatio == 1);
        Assert.Contains(flat.Fibs, fib => fib.Name == "C of A" && fib.ExpectedRatio == 1.618);
        Assert.DoesNotContain(flat.Fibs, fib => fib.Name == "C of A" && fib.ExpectedRatio == 0.618);
    }

    [Fact]
    public void Impulse_pivots_stay_when_no_corrective_ends_later()
    {
        (int Bar, double Price, SwingKind Kind)[] clean =
        [
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 145, SwingKind.Low),
            (5, 175, SwingKind.High),
        ];
        Bar[] bars = Bars(clean);
        Swing[] swings = Swings(clean);
        Pattern impulse = ImpulseScanner.Select(bars, swings).Primary!;
        List<Pattern> correctives = CorrectiveScanner.Find(bars, swings, 5);

        Assert.Equal([100d, 120d, 110d, 160d, 145d, 175d], impulse.Pivots.Select(pivot => pivot.Price).ToArray());
        Assert.DoesNotContain(correctives, pattern => pattern.End.BarIndex > impulse.End.BarIndex);
    }

    [Fact]
    public void Textbook_zigzag_outranks_a_weak_impulse_on_the_same_end()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 90, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 150, SwingKind.High),
            (4, 125, SwingKind.Low),
            (5, 175, SwingKind.High),
        ];
        Bar[] bars = Bars(raw);
        Swing[] swings = Swings(raw);
        var found = ImpulseScanner.Find(bars, swings, 5);
        found.AddRange(CorrectiveScanner.Find(bars, swings, 5));

        Pattern? primary = PatternRank.Choose(found).Primary;

        Assert.NotNull(primary);
        Assert.Equal(PatternFamily.Impulse, primary.Family);
        Assert.Equal(5, primary.End.BarIndex);
        ChartScene scene = SceneBuilder.Build(primary, new SceneOptions(false, false, true));
        Assert.Contains(scene.Labels, label => label.Text == "(1)");
        Assert.Contains(scene.Labels, label => label.Text == "(5)");
        Assert.Contains("guideline score", scene.Reasoning, StringComparison.Ordinal);
    }

    private static string Family(Pattern pattern) =>
        SceneBuilder.Describe(pattern).Split(',', 2)[0].Split(' ', 2)[1];

    private static Pattern Only(PatternFamily family, double origin, double a, double b, double c) =>
        Shapes(origin, a, b, c).Single(pattern => pattern.Family == family);

    private static IReadOnlyList<Pattern> Shapes(double origin, double a, double b, double c) =>
        Corrective.Monowaves(WaveDirection.Bullish, Four(
            (0, origin, SwingKind.Low),
            (1, a, SwingKind.High),
            (2, b, SwingKind.Low),
            (3, c, SwingKind.High)));

    private static (int Bar, double Price, SwingKind Kind)[] Chain(bool triple = false)
    {
        var pivots = new List<(int, double, SwingKind)>
        {
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 140, SwingKind.High),
            (4, 115, SwingKind.Low),
            (5, 150, SwingKind.High),
            (6, 130, SwingKind.Low),
            (7, 160, SwingKind.High),
        };
        if (triple)
        {
            pivots.Add((8, 145, SwingKind.Low));
            pivots.Add((9, 170, SwingKind.High));
            pivots.Add((10, 155, SwingKind.Low));
            pivots.Add((11, 180, SwingKind.High));
        }

        return pivots.ToArray();
    }

    private static Swing[] Four(params (int Bar, double Price, SwingKind Kind)[] pivots) =>
        pivots.Select((pivot, index) => new Swing(
            index,
            pivot.Bar,
            DateTime.UnixEpoch.AddMinutes(pivot.Bar),
            pivot.Price,
            pivot.Kind,
            false)).ToArray();

    private static Swing[] Swings(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select((pivot, index) => new Swing(
            index,
            pivot.Bar,
            DateTime.UnixEpoch.AddMinutes(pivot.Bar),
            pivot.Price,
            pivot.Kind,
            false)).ToArray();

    private static Bar[] Bars(IReadOnlyList<(int Bar, double Price, SwingKind Kind)> raw) =>
        raw.Select(pivot => Bar.Point(pivot.Bar, pivot.Price)).ToArray();
}
