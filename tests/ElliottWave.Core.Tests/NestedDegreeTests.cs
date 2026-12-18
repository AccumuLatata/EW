using Xunit;

namespace ElliottWave.Tests;

public class NestedDegreeTests
{
    [Fact]
    public void Wave1_subdivision_is_motive()
    {
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave1, Piece(PatternFamily.Impulse)));
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave1, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Leading)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave1, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Ending)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave1, Piece(PatternFamily.Zigzag)));
    }

    [Fact]
    public void Wave3_subdivision_is_impulse()
    {
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave3, Piece(PatternFamily.Impulse)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave3, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Ending)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave3, Piece(PatternFamily.Zigzag)));

        Pattern nested = NestedImpulse(NestedImpulsePrices, 2);
        Assert.Equal(PatternFamily.Impulse, nested.Children[2].Family);
        Assert.Equal(5, nested.Children.Count);
        Assert.All(nested.Children, child => Assert.Equal(PatternPhase.Complete, child.Phase));
    }

    [Fact]
    public void Wave5_subdivision_is_motive()
    {
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave5, Piece(PatternFamily.Impulse)));
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave5, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Ending)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave5, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Leading)));
        Assert.Equal(PatternFamily.Impulse, NestedImpulse(NestedImpulsePrices, 2).Children[4].Family);
    }

    [Fact]
    public void Wave2_subdivision_is_corrective()
    {
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave2, Piece(PatternFamily.Zigzag)));
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave2, Piece(PatternFamily.RegularFlat)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave2, Piece(PatternFamily.Impulse)));
        Assert.Equal(PatternFamily.Zigzag, NestedImpulse(NestedImpulsePrices, 2).Children[1].Family);
    }

    [Fact]
    public void Wave4_subdivision_is_corrective()
    {
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave4, Piece(PatternFamily.Zigzag)));
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave4, Piece(PatternFamily.ContractingTriangle)));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave4, Piece(PatternFamily.Impulse)));
        Assert.Equal(PatternFamily.Zigzag, NestedImpulse(NestedImpulsePrices, 2).Children[3].Family);
    }

    [Fact]
    public void Wave2_triangle_is_invalid()
    {
        Pattern triangle = Piece(PatternFamily.ContractingTriangle);
        Assert.False(PatternPositions.TriangleAllowed(WaveSlot.Wave2));
        Assert.False(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave2, triangle));
        Assert.True(Structure.Allows(PatternFamily.Impulse, WaveSlot.Wave4, triangle));

        Assert.False(PatternPositions.IsTriangle(NestedImpulse(NestedImpulsePrices, 2).Children[1]));
        Assert.NotNull(Triangle.Classify(WaveDirection.Bullish, TrianglePivots()));
        Assert.DoesNotContain(
            Search(NestedImpulsePrices, 2),
            pattern => pattern.Family == PatternFamily.Impulse
                && pattern.Children.Count > 1
                && PatternPositions.IsTriangle(pattern.Children[1]));

        Swing[] swings =
        [
            SwingAt(0, 100, SwingKind.Low),
            SwingAt(1, 150, SwingKind.High),
            SwingAt(2, 120, SwingKind.Low),
            SwingAt(3, 200, SwingKind.High),
            SwingAt(4, 170, SwingKind.Low),
            SwingAt(5, 230, SwingKind.High),
        ];
        var offered = new List<Pattern>
        {
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[0], swings[1]]),
            PatternOf(PatternFamily.ContractingTriangle, WaveDirection.Bearish, [swings[1], swings[2]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [swings[1], swings[2]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[2], swings[3]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [swings[3], swings[4]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[4], swings[5]]),
        };
        Assert.Contains(offered, pattern => pattern.Family == PatternFamily.ContractingTriangle && pattern.Origin.Sequence == swings[1].Sequence);
        Bar[] bars = swings.Select(swing => Bar.Point(swing.BarIndex, swing.Price)).ToArray();
        List<Pattern> nested = NestedSearch.Complete(bars, swings, offered, 2, Degree.Minute);
        Pattern built = Assert.Single(nested, pattern => pattern.Family == PatternFamily.Impulse && pattern.Children.Count == 5);
        Assert.Equal(PatternFamily.Zigzag, built.Children[1].Family);
        Assert.Contains(
            nested,
            pattern => pattern.Family == PatternFamily.Zigzag
                && pattern.Children.Count > 1
                && PatternPositions.IsTriangle(pattern.Children[1]));
        Assert.DoesNotContain(
            nested,
            pattern => pattern.Family == PatternFamily.Impulse
                && pattern.Children.Count > 1
                && PatternPositions.IsTriangle(pattern.Children[1]));
    }

    [Fact]
    public void Zigzag_a_is_motive()
    {
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveA, Piece(PatternFamily.Impulse)));
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveA, Piece(PatternFamily.ExpandingDiagonal, DiagonalStyle.Leading)));
        Assert.False(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveA, Piece(PatternFamily.Zigzag)));
        Assert.False(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveA, Piece(PatternFamily.ExpandingDiagonal, DiagonalStyle.Ending)));
    }

    [Fact]
    public void Zigzag_b_is_corrective()
    {
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveB, Piece(PatternFamily.Zigzag)));
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveB, Piece(PatternFamily.ExpandedFlat)));
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveB, Piece(PatternFamily.ContractingTriangle)));
        Assert.False(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveB, Piece(PatternFamily.Impulse)));
    }

    [Fact]
    public void Zigzag_c_is_motive()
    {
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveC, Piece(PatternFamily.Impulse)));
        Assert.True(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveC, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Ending)));
        Assert.False(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveC, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Leading)));
        Assert.False(Structure.Allows(PatternFamily.Zigzag, WaveSlot.WaveC, Piece(PatternFamily.RegularFlat)));
    }

    [Fact]
    public void Flat_subdivides_335()
    {
        Assert.True(Structure.Allows(PatternFamily.ExpandedFlat, WaveSlot.WaveA, Piece(PatternFamily.Zigzag)));
        Assert.True(Structure.Allows(PatternFamily.RegularFlat, WaveSlot.WaveB, Piece(PatternFamily.RegularFlat)));
        Assert.True(Structure.Allows(PatternFamily.RunningFlat, WaveSlot.WaveC, Piece(PatternFamily.Impulse)));
        Assert.False(Structure.Allows(PatternFamily.ExpandedFlat, WaveSlot.WaveA, Piece(PatternFamily.Impulse)));
        Assert.False(Structure.Allows(PatternFamily.RegularFlat, WaveSlot.WaveB, Piece(PatternFamily.Impulse)));
    }

    [Fact]
    public void Flat_c_is_motive()
    {
        Assert.True(Structure.Allows(PatternFamily.RegularFlat, WaveSlot.WaveC, Piece(PatternFamily.Impulse)));
        Assert.True(Structure.Allows(PatternFamily.ExpandedFlat, WaveSlot.WaveC, Piece(PatternFamily.ExpandingDiagonal, DiagonalStyle.Ending)));
        Assert.False(Structure.Allows(PatternFamily.RunningFlat, WaveSlot.WaveC, Piece(PatternFamily.Zigzag)));
    }

    [Fact]
    public void Triangle_legs_are_threes()
    {
        Assert.True(PatternPositions.TriangleAllowed(WaveSlot.WaveE));
        Assert.False(PatternPositions.TriangleAllowed(WaveSlot.WaveD));
        foreach (WaveSlot slot in new[] { WaveSlot.WaveA, WaveSlot.WaveB, WaveSlot.WaveC, WaveSlot.WaveD })
        {
            Assert.True(Structure.Allows(PatternFamily.ContractingTriangle, slot, Piece(PatternFamily.Zigzag)));
            Assert.False(Structure.Allows(PatternFamily.BarrierTriangle, slot, Piece(PatternFamily.ContractingTriangle)));
            Assert.False(Structure.Allows(PatternFamily.ExpandingTriangle, slot, Piece(PatternFamily.Impulse)));
        }

        Assert.True(Structure.Allows(PatternFamily.ContractingTriangle, WaveSlot.WaveE, Piece(PatternFamily.BarrierTriangle)));
        Assert.True(Structure.Allows(PatternFamily.ContractingTriangle, WaveSlot.WaveE, Piece(PatternFamily.Zigzag)));
    }

    [Fact]
    public void Ending_diagonal_legs_are_zigzags()
    {
        Pattern[] zigzags = [Piece(PatternFamily.Zigzag), Piece(PatternFamily.Zigzag), Piece(PatternFamily.Zigzag), Piece(PatternFamily.Zigzag), Piece(PatternFamily.Zigzag)];
        Assert.Equal(DiagonalStyle.Ending, Structure.Label(zigzags));
        Assert.True(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave1, Piece(PatternFamily.Zigzag), DiagonalStyle.Ending));
        Assert.False(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave3, Piece(PatternFamily.Impulse), DiagonalStyle.Ending));

        Pattern? diagonal = Search([100, 130, 115, 135, 122, 132], 1)
            .FirstOrDefault(pattern => pattern.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal);
        Assert.NotNull(diagonal);
        Assert.Equal(DiagonalStyle.Ending, diagonal.Style);
        Assert.Empty(diagonal.Children);
    }

    [Fact]
    public void Leading_diagonal_accepts_both_internal_forms()
    {
        Pattern impulse = Piece(PatternFamily.Impulse);
        Pattern zigzag = Piece(PatternFamily.Zigzag);
        Pattern flat = Piece(PatternFamily.RegularFlat);
        Assert.Equal(DiagonalStyle.Leading, Structure.Label([impulse, zigzag, impulse, zigzag, impulse]));
        Assert.Equal(DiagonalStyle.Leading, Structure.Label([zigzag, flat, zigzag, flat, zigzag]));
        Assert.True(Structure.Allows(PatternFamily.ExpandingDiagonal, WaveSlot.Wave1, impulse, DiagonalStyle.Leading));
        Assert.True(Structure.Allows(PatternFamily.ExpandingDiagonal, WaveSlot.Wave2, zigzag, DiagonalStyle.Leading));
        Assert.True(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave1, zigzag, DiagonalStyle.Leading));
        Assert.True(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave4, flat, DiagonalStyle.Leading));
        Assert.False(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave2, impulse, DiagonalStyle.Leading));
    }

    [Fact]
    public void Combination_components_are_corrective()
    {
        Assert.True(Structure.Allows(PatternFamily.DoubleThree, WaveSlot.LastActionary, Piece(PatternFamily.Zigzag)));
        Assert.True(Structure.Allows(PatternFamily.TripleThree, WaveSlot.FinalX, Piece(PatternFamily.RegularFlat)));
        Assert.True(Structure.Allows(PatternFamily.DoubleThree, WaveSlot.LastActionary, Piece(PatternFamily.ContractingTriangle)));
        Assert.False(Structure.Allows(PatternFamily.DoubleThree, WaveSlot.WaveA, Piece(PatternFamily.ContractingTriangle)));
        Assert.False(Structure.Allows(PatternFamily.TripleZigzag, WaveSlot.LastActionary, Piece(PatternFamily.Impulse)));
        Assert.False(Structure.Allows(PatternFamily.DoubleZigzag, WaveSlot.FinalX, Piece(PatternFamily.Impulse)));

        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 150, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 160, SwingKind.High),
            (4, 140, SwingKind.Low),
            (5, 155, SwingKind.High),
            (6, 145, SwingKind.Low),
            (7, 158, SwingKind.High),
        ];
        Swing[] swings = raw.Select(pivot => new Swing(pivot.Bar, pivot.Bar, DateTime.UnixEpoch.AddMinutes(pivot.Bar), pivot.Price, pivot.Kind, false)).ToArray();
        Pattern? combination = TriangleScanner.Find(swings, 5, CorrectiveScanner.Find(swings.Select(swing => Bar.Point(swing.BarIndex, swing.Price)).ToArray(), swings, 5))
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.DoubleThree);
        Assert.NotNull(combination);
        Assert.NotEmpty(combination.Children);
        Assert.All(combination.Children, child =>
        {
            Assert.NotEqual(PatternFamily.Impulse, child.Family);
            Assert.False(child.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal);
        });
    }

    [Fact]
    public void Degree_is_relative_to_the_anchor()
    {
        Pattern nested = NestedImpulse(NestedImpulsePrices, 2, "Primary");
        Assert.Equal("Primary", nested.Degree);
        Assert.All(nested.Children, child => Assert.Equal("Intermediate", child.Degree));
        Assert.Equal("Minuette", Degree.Child(Degree.Minute));
        Assert.Equal("Submicro", Degree.Child("Submicro"));

        Pattern minute = Search([100, 120, 110, 160, 145, 175], 1).First(pattern => pattern.Family == PatternFamily.Impulse);
        ChartScene scene = SceneBuilder.Build(minute, SceneOptions.LabelsOnly);
        Assert.Equal(["((i))", "((ii))", "((iii))", "((iv))", "((v))"], scene.Labels.Select(label => label.Text).ToArray());
    }

    [Fact]
    public void Degree_names_match_the_orthodox_list()
    {
        Assert.Equal(
            ["Submicro", "Micro", "Subminuette", "Minuette", "Minute", "Minor", "Intermediate", "Primary", "Cycle", "Supercycle", "Grand Supercycle"],
            Degree.SmallestToLargest);
    }

    [Fact]
    public void Subwave_is_contained_by_its_parent()
    {
        Swing origin = SwingAt(0, 100, SwingKind.Low);
        Swing start = SwingAt(1, 190, SwingKind.High);
        Swing endA = SwingAt(2, 160, SwingKind.Low);
        Swing endB = SwingAt(3, 90, SwingKind.High);
        Swing endC = SwingAt(4, 150, SwingKind.Low);
        Pattern flat = PatternOf(PatternFamily.ExpandedFlat, WaveDirection.Bearish, [start, endA, endB, endC]);
        Assert.True(Structure.MayPassOrigin(flat));
        Assert.True(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, flat, Index));

        Pattern breached = PatternOf(PatternFamily.ExpandedFlat, WaveDirection.Bearish, [start, SwingAt(2, 80, SwingKind.Low), endB, endC]);
        Assert.False(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, breached, Index));

        Pattern zigzag = PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [start, endA, endB, endC]);
        Assert.False(Structure.MayPassOrigin(zigzag));
        Assert.False(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, zigzag, Index));

        Pattern late = PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [start, endA, SwingAt(9, 170, SwingKind.High), endC]);
        Assert.False(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, late, Index));
    }

    [Fact]
    public void Search_depth_is_capped_at_four()
    {
        Assert.Equal(3, AnalysisRequest.Default.ClampedDepth);
        Assert.Equal(4, new AnalysisRequest(14, 1.5, 400, 5, 9).ClampedDepth);
        Assert.Equal(1, new AnalysisRequest(14, 1.5, 400, 5, 0).ClampedDepth);
        Assert.Equal(Degree.Minute, Degree.Normalize(null));
    }

    [Fact]
    public void Search_keeps_the_last_64_swings()
    {
        Swing[] swings = Enumerable.Range(0, 70)
            .Select(index => SwingAt(index, index, index % 2 == 0 ? SwingKind.Low : SwingKind.High))
            .ToArray();
        IReadOnlyList<Swing> kept = ElliottWaveAnalyzer.RetainRecent(swings);
        Assert.Equal(64, kept.Count);
        Assert.Equal(6, kept[0].BarIndex);
        Assert.Equal(69, kept[^1].BarIndex);

        Bar[] bars = Enumerable.Range(0, 90).Select(index => Bar.Point(index, 40 + (index * 0.7) + (index % 2 == 0 ? 0 : 5))).ToArray();
        CountSet selection = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 5000, 5, 1));
        Assert.Equal(NestedSearch.SwingCapNotice, selection.Notice);
        ChartScene scene = SceneBuilder.Build(selection.Primary, new SceneOptions(false, false, true), notice: selection.Notice);
        Assert.Contains("Swing cap was hit.", scene.Reasoning, StringComparison.Ordinal);
        if (selection.Primary is not null)
            Assert.True(selection.Primary.Origin.BarIndex >= 6);
    }

    [Fact]
    public void Monowave_impulse_at_depth_1_still_counts()
    {
        Pattern? shallow = Search([100, 120, 110, 160, 145, 175], 1)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.End.BarIndex == 5);
        Assert.NotNull(shallow);
        Assert.Empty(shallow.Children);
        Assert.Equal(Degree.Minute, shallow.Degree);

        Assert.DoesNotContain(Search([100, 120, 110, 160, 145, 175], 2), pattern => pattern.Family == PatternFamily.Impulse);
    }

    [Fact]
    public void Session_sized_window_meets_the_time_budget()
    {
        var bars = new Bar[2000];
        for (int i = 0; i < bars.Length; i++)
        {
            double price = 100 + Math.Sin(i / 3.0) * 8 + (i % 17) * 0.15;
            bars[i] = Bar.Point(i, price);
        }

        var watch = System.Diagnostics.Stopwatch.StartNew();
        ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(14, 1.5, 2000, 5, 3, Degree.Minute));
        watch.Stop();
        Assert.True(watch.Elapsed.TotalMilliseconds < 250, $"elapsed {watch.Elapsed.TotalMilliseconds:0} ms");
    }

    private static readonly double[] NestedImpulsePrices =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static List<Pattern> Search(double[] prices, int depth, string anchor = Degree.Minute)
    {
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 3, 0.05));
        var found = ImpulseScanner.Find(bars, swings, 5);
        found.AddRange(CorrectiveScanner.Find(bars, swings, 5));
        found.AddRange(TriangleScanner.Find(swings, 5, found));
        found.AddRange(DiagonalScanner.Find(swings, 5));
        return NestedSearch.Complete(bars, swings, found, depth, anchor);
    }

    private static Pattern NestedImpulse(double[] prices, int depth, string anchor = Degree.Minute)
    {
        Pattern? nested = Search(prices, depth, anchor)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.Children.Count == 5);
        Assert.NotNull(nested);
        return nested;
    }

    private static Swing[] TrianglePivots() =>
    [
        SwingAt(0, 90, SwingKind.Low),
        SwingAt(10, 140, SwingKind.High),
        SwingAt(20, 100, SwingKind.Low),
        SwingAt(30, 120, SwingKind.High),
        SwingAt(32, 116, SwingKind.Low),
        SwingAt(40, 118, SwingKind.High),
    ];

    private static Pattern Piece(PatternFamily family, DiagonalStyle style = DiagonalStyle.Unassigned, bool running = false) =>
        PatternOf(family, WaveDirection.Bullish, [SwingAt(0, 10, SwingKind.Low), SwingAt(1, 20, SwingKind.High)], style, running);

    private static Pattern PatternOf(
        PatternFamily family,
        WaveDirection direction,
        Swing[] pivots,
        DiagonalStyle style = DiagonalStyle.Unassigned,
        bool running = false) =>
        new(
            family,
            direction,
            Degree.Minute,
            pivots,
            [],
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            false,
            0,
            0,
            pivots[0].Price,
            "",
            [],
            [],
            [],
            running,
            style);

    private static Swing SwingAt(int bar, double price, SwingKind kind) =>
        new(bar, bar, DateTime.UnixEpoch.AddMinutes(bar), price, kind, false);

    private static int Index(Swing swing) => swing.Sequence;
}
