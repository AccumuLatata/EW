using Xunit;

namespace ElliottWave.Tests;

public class LiveHypothesisTests
{
    [Fact]
    public void Closed_swing_does_not_move()
    {
        Bar[] first = Path(48);
        var request = new AnalysisRequest(3, 0.4, 12, 5, 1);
        var cache = new AnalysisCache();
        cache.OnBarClose(first, request, "TEST", "1m");

        IReadOnlyList<Swing> full = ZigZag.Detect(first, Atr.Reversal(first, request.AtrLength, request.AtrMultiple));
        Swing expected = full.First(swing => !swing.IsDeveloping);
        Assert.Equal(expected.TimeUtc, cache.ConfirmedPivots[0].TimeUtc);
        Assert.Equal(expected.Price, cache.ConfirmedPivots[0].Price);

        Bar[] appended = first.Concat(Path(30, first.Length, first[^1].Close)).ToArray();
        Assert.True(appended.Length > request.WindowBars);
        cache.OnBarClose(appended, request, "TEST", "1m");
        Assert.Equal(expected.TimeUtc, cache.ConfirmedPivots[0].TimeUtc);
        Assert.Equal(expected.Price, cache.ConfirmedPivots[0].Price);

        int windowStart = appended[^request.WindowBars].Index;
        if (cache.Counts.Primary is not null)
            Assert.True(cache.Counts.Primary.End.BarIndex >= windowStart);
        if (cache.Counts.Alternate is not null)
            Assert.True(cache.Counts.Alternate.End.BarIndex >= windowStart);

        Bar[] probe = Points(0, 10, 4);
        IReadOnlyList<Swing> closed = ZigZag.Detect(probe, 5, lastBarConfirms: true);
        IReadOnlyList<Swing> forming = ZigZag.Detect(probe, 5, lastBarConfirms: false);
        Assert.Contains(closed, swing => !swing.IsDeveloping && swing.Price == 10);
        Assert.DoesNotContain(forming, swing => !swing.IsDeveloping && swing.Price == 10);
        Assert.Equal(10, forming.Single(swing => swing.IsDeveloping).Price);

        Bar[] extended = Points(0, 10, 12);
        IReadOnlyList<Swing> moved = ZigZag.Detect(extended, 5, lastBarConfirms: false);
        Assert.Equal(12, moved.Single(swing => swing.IsDeveloping).Price);
        Assert.DoesNotContain(moved, swing => !swing.IsDeveloping && swing.Price == 12);
    }

    [Fact]
    public void New_tick_does_not_mark_the_count_dirty()
    {
        var cache = new AnalysisCache();
        Bar[] bars = Path(20);
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.4, 50, 5, 1), "TEST", "1m");
        Assert.False(cache.Dirty);
        int calls = cache.AnalyzeCalls;

        cache.OnTick(bars[^1].Close + 1, "TEST", "1m");

        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.False(cache.Dirty);
        Assert.Equal(bars[^1].Close + 1, cache.LastPrice);
    }

    [Fact]
    public void Active_count_has_one_invalidation()
    {
        Pattern phase = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Wave4,
            PivotStatus.Developing,
            [100, 120.019, 110, 160, 145],
            developingEnd: true);
        Pattern drawn = LiveRules.Apply(phase, 0.01, latestBar: 4);
        Assert.Equal(120.01, drawn.InvalidationPrice, 6);
        Assert.Equal("Extreme of wave 1", drawn.InvalidationRule);

        ChartScene scene = SceneBuilder.Build(drawn, new SceneOptions(true, true, true));
        Assert.Equal(1, scene.Lines.Count(line => line.Kind == StrokeKind.Invalidation));
        Assert.Equal(120.01, scene.Lines.Single(line => line.Kind == StrokeKind.Invalidation).Price1, 6);
        Assert.Contains("Extreme of wave 1", scene.Reasoning, StringComparison.Ordinal);

        Pattern bearish = LiveRules.Apply(
            Bare(
                PatternFamily.Impulse,
                WaveDirection.Bearish,
                PatternPhase.Wave4,
                PivotStatus.Developing,
                [200, 180.001, 190, 140, 155],
                developingEnd: true),
            0.01,
            latestBar: 4);
        Assert.Equal(180.01, bearish.InvalidationPrice, 6);

        Pattern wave1 = LiveRules.Apply(
            Bare(PatternFamily.Impulse, WaveDirection.Bullish, PatternPhase.Wave1, PivotStatus.Developing, [100, 120], developingEnd: true),
            0.01,
            latestBar: 1);
        Assert.False(double.IsFinite(wave1.InvalidationPrice));
        ChartScene open = SceneBuilder.Build(wave1, new SceneOptions(false, false, true));
        Assert.DoesNotContain(open.Lines, line => line.Kind == StrokeKind.Invalidation);
    }

    [Fact]
    public void Targets_are_zones()
    {
        Pattern impulse = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Wave5,
            PivotStatus.Developing,
            [100, 120, 110, 160, 145, 170],
            developingEnd: true);
        DateTime end = impulse.End.TimeUtc;
        impulse = impulse with
        {
            Fibs =
            [
                new FibEvidence("Fib cluster", end, end, 188, 190, 192, 190, 2),
                new FibEvidence("Fib cluster", end, end, 188, 190, 192, 190, 2),
            ],
        };

        ChartScene hidden = SceneBuilder.Build(impulse, new SceneOptions(false, false, false));
        Assert.DoesNotContain(hidden.Lines, line => line.Kind == StrokeKind.Target);

        ChartScene shown = SceneBuilder.Build(impulse, new SceneOptions(false, false, false, ShowTargets: true));
        Assert.Equal(1, shown.Lines.Count(line => line.Kind == StrokeKind.Target));
        ChartLine cluster = shown.Lines.Single(line => line.Kind == StrokeKind.Target);
        Assert.Equal(188, Math.Min(cluster.Price1, cluster.Price2));
        Assert.Equal(192, Math.Max(cluster.Price1, cluster.Price2));

        Pattern triangle = Bare(
            PatternFamily.ContractingTriangle,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 140, 110, 130, 115, 125],
            developingEnd: false);
        DateTime triangleEnd = triangle.End.TimeUtc;
        triangle = triangle with
        {
            Fibs =
            [
                new FibEvidence("Triangle thrust", triangleEnd, triangleEnd, 125, 150, 40, 155, 5),
                new FibEvidence("Triangle thrust", triangleEnd, triangleEnd, 125, 160, 40, 155, 5),
            ],
        };
        ChartScene thrust = SceneBuilder.Build(triangle, new SceneOptions(false, false, false, ShowTargets: true));
        Assert.Equal(1, thrust.Lines.Count(line => line.Kind == StrokeKind.Target));
        ChartLine zone = thrust.Lines.Single(line => line.Kind == StrokeKind.Target);
        Assert.Equal(150, Math.Min(zone.Price1, zone.Price2));
        Assert.Equal(160, Math.Max(zone.Price1, zone.Price2));

        Pattern behind = impulse with
        {
            Fibs = [new FibEvidence("Fib cluster", end, end, 170, 150, 150, 150, 0)],
        };
        ChartScene none = SceneBuilder.Build(behind, new SceneOptions(false, false, false, ShowTargets: true));
        Assert.DoesNotContain(none.Lines, line => line.Kind == StrokeKind.Target);

        Pattern projected = impulse with
        {
            Fibs = [new FibEvidence("Wave 5 versus wave 1", end, end, 170, 188, 1, 1, 0)],
        };
        ChartScene fallback = SceneBuilder.Build(projected, new SceneOptions(false, false, false, ShowTargets: true));
        ChartLine level = Assert.Single(fallback.Lines, line => line.Kind == StrokeKind.Target);
        Assert.Equal(188, level.Price1);
        Assert.Equal("Wave 5 versus wave 1", level.Label);
        Assert.Equal(level.Time1, level.Time2);

        double[] nestedPrices =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] nestedBars = nestedPrices.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        CountSet nested = ElliottWaveAnalyzer.Analyze(nestedBars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(nested.Primary);
        Assert.Contains(nested.Primary.Fibs, fib => fib.Name == "Time of waves 1 and 5");
        ChartScene timed = SceneBuilder.Build(nested.Primary, new SceneOptions(false, false, false, ShowTargets: true), latestAtr: 40, bars: nestedBars);
        ChartLine window = Assert.Single(timed.Lines, line => line.Kind == StrokeKind.Target);
        Assert.True(window.Time2 > window.Time1);

        Pattern distant = impulse with
        {
            Fibs = [new FibEvidence("Wave 5 versus wave 1", end, end, 170, 250, 1, 1, 0)],
        };
        ChartScene capped = SceneBuilder.Build(distant, new SceneOptions(false, false, false, ShowTargets: true), latestAtr: 5);
        Assert.DoesNotContain(capped.Lines, line => line.Kind == StrokeKind.Target);
    }

    [Fact]
    public void Alert_fires_once_per_event()
    {
        Bar[] forming = Points(0, 10, 4);
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1, LastBarForming: true);
        var cache = new AnalysisCache();
        cache.OnBarClose(forming, request, "TEST", "1m");
        Assert.Empty(cache.Pending);

        Bar[] confirmed = Points(0, 10, 4, 6);
        cache.OnBarClose(confirmed, request with { LastBarForming = true }, "TEST", "1m");
        Assert.Contains(cache.Pending, alert => alert.EventType == "WaveCompleted");

        cache.OnBarClose(confirmed, request, "TEST", "1m");
        Assert.DoesNotContain(cache.Pending, alert => alert.EventType == "WaveCompleted");

        var touch = new AnalysisCache();
        touch.OnBarClose(Path(16), new AnalysisRequest(3, 0.4, 50, 5, 1), "TEST", "1m");
        Pattern? primary = touch.Counts.Primary;
        Assert.NotNull(primary);
        Assert.True(double.IsFinite(primary.InvalidationPrice));
        double level = primary.InvalidationPrice;
        touch.OnTick(level, "TEST", "1m");
        Assert.Contains(touch.Pending, alert => alert.EventType == "InvalidationTouched");
        int afterClose = touch.AnalyzeCalls;
        touch.OnTick(level, "TEST", "1m");
        Assert.DoesNotContain(touch.Pending, alert => alert.EventType == "InvalidationTouched");
        Assert.Equal(afterClose, touch.AnalyzeCalls);
        Assert.False(touch.Dirty);
    }

    [Fact]
    public void Forming_bar_keeps_the_developing_pivot_until_confirm()
    {
        // Pine wave-complete alerts keep developing pivot times on an unconfirmed tick
        // and fire on the confirming execution. LastBarForming is that forming bar.
        Bar[] forming = Points(0, 10, 4);
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1, LastBarForming: true);
        var cache = new AnalysisCache();
        cache.OnBarClose(forming, request, "TEST", "1m");
        Assert.Empty(cache.Pending);
        Assert.Contains(cache.RunSwings, swing => swing.IsDeveloping);

        int calls = cache.AnalyzeCalls;
        cache.OnTick(forming[^1].Close, "TEST", "1m");
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.DoesNotContain(cache.Pending, alert => alert.EventType == "WaveCompleted");

        Bar[] confirmed = Points(0, 10, 4, 6);
        cache.OnBarClose(confirmed, request with { LastBarForming = true }, "TEST", "1m");
        Assert.Contains(cache.Pending, alert => alert.EventType == "WaveCompleted");
    }

    [Fact]
    public void Primary_is_the_best_current_hypothesis()
    {
        Pattern phase = Bare(
            PatternFamily.Zigzag,
            WaveDirection.Bullish,
            PatternPhase.WaveB,
            PivotStatus.Developing,
            [100, 140, 120],
            developingEnd: true,
            score: 50,
            endBar: 10);
        Pattern impulse = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [90, 110, 100, 130, 115, 140],
            developingEnd: false,
            score: 80,
            endBar: 10,
            invalidation: 90,
            rule: "Origin of wave 1");
        Pattern earlier = Bare(
            PatternFamily.Zigzag,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [80, 120, 100, 150],
            developingEnd: false,
            score: 99,
            endBar: 4,
            invalidation: 80,
            rule: "Origin of A");

        CountSet open = PatternRank.Choose([phase, impulse, earlier], lastPrice: 100, latestSwingBar: 10);
        Assert.Equal(PatternFamily.Impulse, open.Primary!.Family);
        Assert.Equal(80, open.Primary.NormalizedScore);

        CountSet touched = PatternRank.Choose([phase, impulse, earlier], lastPrice: 90, latestSwingBar: 10);
        Assert.Equal(PatternFamily.Zigzag, touched.Primary!.Family);
        Assert.Equal(PatternPhase.WaveB, touched.Primary.Phase);
        Assert.True(touched.Primary.LastPivotDeveloping);
        Assert.Equal(10, touched.Primary.End.BarIndex);
        Assert.NotEqual(99, touched.Primary.NormalizedScore);

        Pattern earlyOrigin = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 120, 110, 140, 130, 160],
            developingEnd: false,
            score: 40,
            endBar: 10,
            originBar: 0);
        Pattern lateOrigin = Bare(
            PatternFamily.Zigzag,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 130, 110, 150],
            developingEnd: false,
            score: 40,
            endBar: 10,
            originBar: 2);
        CountSet tie = PatternRank.Choose([lateOrigin, earlyOrigin], lastPrice: 200, latestSwingBar: 10);
        Assert.Equal(PatternFamily.Impulse, tie.Primary!.Family);
        Assert.Equal(0, tie.Primary.Origin.BarIndex);
    }

    [Fact]
    public void Alternate_is_structurally_different()
    {
        Pattern primary = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 120, 110, 140, 130, 160],
            developingEnd: false,
            score: 50,
            endBar: 10);
        Pattern shifted = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 120, 110, 140, 130, 161],
            developingEnd: false,
            score: 90,
            endBar: 11,
            bars: [0, 2, 4, 6, 8, 11]);
        Pattern zigzag = Bare(
            PatternFamily.Zigzag,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 150, 120, 170],
            developingEnd: false,
            score: 40,
            endBar: 10);

        CountSet ranked = PatternRank.Choose([primary, shifted, zigzag], lastPrice: 200, latestSwingBar: 11);
        Assert.Equal(90, ranked.Primary!.NormalizedScore);
        Assert.NotNull(ranked.Alternate);
        Assert.Equal(PatternFamily.Zigzag, ranked.Alternate.Family);
        Assert.True(PatternRank.StructurallyDifferent(ranked.Alternate, ranked.Primary));
        Assert.False(PatternRank.StructurallyDifferent(shifted, primary));

        Pattern uniform = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 120, 110, 140, 130, 160],
            developingEnd: false,
            score: 70,
            endBar: 11,
            bars: [1, 3, 5, 7, 9, 11]);
        Assert.False(PatternRank.StructurallyDifferent(uniform, primary));
    }

    [Fact]
    public void Failed_hard_rule_is_absent()
    {
        Pattern valid = Bare(
            PatternFamily.Zigzag,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            [100, 140, 120, 160],
            developingEnd: false,
            score: 40,
            endBar: 6);
        Pattern broken = valid with
        {
            Family = PatternFamily.Impulse,
            NormalizedScore = 90,
            Rules = [new RuleCheck("IMP-4", false, true, "Wave 4 overlaps wave 1.")],
        };

        CountSet ranked = PatternRank.Choose([broken, valid], lastPrice: 200, latestSwingBar: 6);
        Assert.Equal(PatternFamily.Zigzag, ranked.Primary!.Family);
        Assert.Null(ranked.Alternate);

        double[] overlap = [100, 120, 110, 160, 115, 175];
        Bar[] bars = overlap.Select((price, index) => Bar.Point(index, price)).ToArray();
        CountSet selection = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.4, 50, 5, 1));
        Assert.False(selection.Primary?.Family == PatternFamily.Impulse && selection.Primary.Pivots.Count == 6
            && selection.Primary.Pivots[4].Price == 115);
        Assert.False(selection.Alternate?.Family == PatternFamily.Impulse && selection.Alternate.Pivots.Count == 6
            && selection.Alternate.Pivots[4].Price == 115);

        Pattern failedChild = valid with
        {
            Family = PatternFamily.Zigzag,
            NormalizedScore = 20,
            Rules = [new RuleCheck("ZIG-2", false, true, "Wave B passed the start of wave A.")],
        };
        Pattern parent = valid with
        {
            Family = PatternFamily.Impulse,
            NormalizedScore = 90,
            Children = [failedChild],
            Rules = [new RuleCheck("fixture", true, true, "fixture")],
        };
        CountSet nested = PatternRank.Choose([parent, valid], lastPrice: 200, latestSwingBar: 6);
        Assert.Equal(PatternFamily.Zigzag, nested.Primary!.Family);
        Assert.NotSame(parent, nested.Primary);
        Assert.NotSame(parent, nested.Alternate);
        Assert.Null(nested.Alternate);
    }

    [Fact]
    public void Developing_pivot_is_a_hollow_glyph()
    {
        Pattern phase = Bare(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            PatternPhase.Wave2,
            PivotStatus.Developing,
            [100, 120, 110],
            developingEnd: true);
        ChartScene scene = SceneBuilder.Build(phase, new SceneOptions(false, false, true));
        Assert.Contains(scene.Labels, label => label.Hollow);
        Assert.All(scene.Labels, label => Assert.DoesNotContain("?", label.Text, StringComparison.Ordinal));
        Assert.Contains("last pivot unconfirmed", scene.Reasoning, StringComparison.Ordinal);
        Assert.Equal("(2)", scene.Labels.Single(label => label.Hollow).Text);
    }

    [Fact]
    public void Developing_diagonal_and_triangle_keep_the_hard_rules()
    {
        Swing[] percent =
        [
            SwingAt(0, 0, 10, SwingKind.Low),
            SwingAt(1, 1, 20, SwingKind.High),
            SwingAt(2, 2, 18, SwingKind.Low),
            SwingAt(3, 3, 30, SwingKind.High),
            SwingAt(4, 4, 19, SwingKind.Low),
            SwingAt(5, 5, 34, SwingKind.High, developing: true),
        ];
        Bar[] percentBars = percent.Select(pivot => Bar.Point(pivot.BarIndex, pivot.Price)).ToArray();
        Assert.Null(Diagonal.Classify(WaveDirection.Bullish, percent));
        Assert.DoesNotContain(
            PhaseBuilder.Build(percentBars, percent, "Minute", 5),
            phase => phase.Family == PatternFamily.ExpandingDiagonal && phase.Pivots.Count == 6);

        Swing[] tie =
        [
            SwingAt(0, 0, 100, SwingKind.Low),
            SwingAt(1, 1, 130, SwingKind.High),
            SwingAt(2, 2, 115, SwingKind.Low),
            SwingAt(3, 3, 135, SwingKind.High),
            SwingAt(4, 4, 122, SwingKind.Low),
            SwingAt(5, 5, 142, SwingKind.High, developing: true),
        ];
        Bar[] tieBars = tie.Select(pivot => Bar.Point(pivot.BarIndex, pivot.Price)).ToArray();
        Assert.DoesNotContain(
            PhaseBuilder.Build(tieBars, tie, "Minute", 5),
            phase => phase.Family == PatternFamily.ContractingDiagonal && phase.Pivots.Count == 6);

        Pattern connector = Bare(
            PatternFamily.DoubleZigzag,
            WaveDirection.Bullish,
            PatternPhase.Connector,
            PivotStatus.Developing,
            [100, 140, 120, 160, 140],
            developingEnd: true);
        DateTime end = connector.End.TimeUtc;
        connector = connector with
        {
            Fibs =
            [
                new FibEvidence("Fib cluster", end, end, 178, 180, 182, 180, 1),
                new FibEvidence("Fib cluster", end, end, 118, 120, 122, 120, 1),
            ],
        };
        ChartScene connectorScene = SceneBuilder.Build(connector, new SceneOptions(false, false, false, ShowTargets: true));
        ChartLine connectorZone = Assert.Single(connectorScene.Lines, line => line.Kind == StrokeKind.Target);
        Assert.Equal(120, (connectorZone.Price1 + connectorZone.Price2) / 2, 6);

        Pattern triangle = Bare(
            PatternFamily.ContractingTriangle,
            WaveDirection.Bullish,
            PatternPhase.Complete,
            PivotStatus.Developing,
            [100, 140, 110, 130, 115, 125],
            developingEnd: true);
        DateTime triangleEnd = triangle.End.TimeUtc;
        triangle = triangle with
        {
            Fibs =
            [
                new FibEvidence("Triangle thrust", triangleEnd, triangleEnd, 125, 150, 40, 155, 5),
                new FibEvidence("Triangle thrust", triangleEnd, triangleEnd, 125, 160, 40, 155, 5),
            ],
        };
        ChartScene openTriangle = SceneBuilder.Build(triangle, new SceneOptions(false, false, false, ShowTargets: true));
        Assert.DoesNotContain(openTriangle.Lines, line => line.Kind == StrokeKind.Target);
    }

    private static Swing SwingAt(int sequence, int bar, double price, SwingKind kind, bool developing = false) =>
        new(sequence, bar, DateTime.UnixEpoch.AddMinutes(bar), price, kind, developing);

    private static Pattern Bare(
        PatternFamily family,
        WaveDirection direction,
        PatternPhase phase,
        PivotStatus status,
        double[] prices,
        bool developingEnd,
        double score = 1,
        int endBar = -1,
        int originBar = 0,
        double invalidation = double.NaN,
        string rule = "",
        int[]? bars = null)
    {
        int last = endBar >= 0 ? endBar : prices.Length - 1;
        int[] indexes = bars ?? Enumerable.Range(0, prices.Length).Select(i => originBar + (last - originBar) * i / Math.Max(1, prices.Length - 1)).ToArray();
        if (bars is null)
        {
            indexes[0] = originBar;
            indexes[^1] = last;
        }

        Swing[] pivots = prices.Select((price, i) => new Swing(
            i,
            indexes[i],
            DateTime.UnixEpoch.AddMinutes(indexes[i]),
            price,
            i % 2 == 0
                ? (direction == WaveDirection.Bullish ? SwingKind.Low : SwingKind.High)
                : (direction == WaveDirection.Bullish ? SwingKind.High : SwingKind.Low),
            developingEnd && i == prices.Length - 1)).ToArray();

        return new Pattern(
            family,
            direction,
            Pattern.UnassignedDegree,
            pivots,
            [],
            phase,
            status,
            false,
            score,
            score,
            invalidation,
            rule,
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
    }

    private static Bar[] Points(params double[] prices) =>
        prices.Select((price, index) => Bar.Point(index, price)).ToArray();

    private static Bar[] Path(int count, int start = 0, double origin = 100)
    {
        var bars = new Bar[count];
        double price = origin;
        for (int i = 0; i < count; i++)
        {
            double step = ((i + start) % 6) switch
            {
                0 => 4,
                1 => 6,
                2 => -3,
                3 => 5,
                4 => -4,
                _ => 2,
            };
            double next = price + step;
            double high = Math.Max(price, next) + 0.4;
            double low = Math.Min(price, next) - 0.4;
            bars[i] = new Bar(start + i, DateTime.UnixEpoch.AddMinutes(start + i), price, high, low, next, 1);
            price = next;
        }

        return bars;
    }
}
