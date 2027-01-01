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
        Pattern built = LiveImpulseWithTriangleWave4();
        Assert.True(PatternPositions.IsTriangle(built.Children[3]));
        Assert.True(built.Children[3].Pivots.Count > 2);

        Swing[] wickSwings =
        [
            SwingAt(0, 100, SwingKind.Low),
            SwingAt(1, 120, SwingKind.High),
            SwingAt(2, 110, SwingKind.Low),
            SwingAt(3, 160, SwingKind.High),
            SwingAt(5, 130, SwingKind.Low),
            SwingAt(6, 175, SwingKind.High),
        ];
        Bar[] wickBars =
        [
            Bar.Point(0, 100),
            Bar.Point(1, 120),
            Bar.Point(2, 110),
            Bar.Point(3, 160),
            new(4, DateTime.UnixEpoch.AddMinutes(4), 150, 150, 119, 140, 0),
            Bar.Point(5, 130),
            Bar.Point(6, 175),
        ];
        var wickLegs = new List<Pattern>
        {
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [wickSwings[0], wickSwings[1]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [wickSwings[1], wickSwings[2]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [wickSwings[2], wickSwings[3]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [wickSwings[3], wickSwings[4]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [wickSwings[4], wickSwings[5]]),
        };
        Assert.DoesNotContain(
            NestedSearch.Complete(wickBars, wickSwings, wickLegs, 2, Degree.Minute),
            pattern => pattern.Family == PatternFamily.Impulse);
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
        Assert.False(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave1, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Ending), DiagonalStyle.Leading));
        Assert.True(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave1, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Leading), DiagonalStyle.Leading));
        Assert.False(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave3, Piece(PatternFamily.ContractingDiagonal, DiagonalStyle.Leading), DiagonalStyle.Leading));
        Assert.True(Structure.Allows(PatternFamily.ContractingDiagonal, WaveSlot.Wave5, Piece(PatternFamily.ExpandingDiagonal, DiagonalStyle.Ending), DiagonalStyle.Leading));
        Assert.DoesNotContain(
            Search([100, 130, 115, 135, 122, 132], 2),
            pattern => pattern.Style == DiagonalStyle.Leading
                && pattern.Children.Count > 0
                && pattern.Children[0].Style == DiagonalStyle.Ending);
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

        Pattern? nested = NestedTripleZigzag(3);
        Assert.NotNull(nested);
        Assert.Equal(Degree.Minute, nested.Degree);
        Assert.All(nested.Children, child =>
        {
            Assert.Equal("Minuette", child.Degree);
            Assert.NotEmpty(child.Children);
            Assert.False(PatternPositions.IsTriangle(child));
        });
        Pattern measured = DegreeMeasure.Assign(nested);
        Assert.Equal(DegreeMeasure.Of(nested), measured.Degree);
        Assert.All(measured.Children, child => Assert.Equal(Degree.Child(measured.Degree), child.Degree));
        Assert.Null(NestedTripleZigzag(3, triangleOnFirstX: true));
        Assert.NotNull(NestedTripleZigzag(3, triangleOnFinalX: true));
    }

    [Fact]
    public void Measured_degree_follows_percent_travel()
    {
        double[] small = [100, 101, 100.4, 102, 101.2, 103];
        double[] large = [100, 110, 104, 120, 112, 130];
        CountSet smallCounts = ElliottWaveAnalyzer.Analyze(small.Select((price, index) => Bar.Point(index, price)).ToArray(), new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        CountSet largeCounts = ElliottWaveAnalyzer.Analyze(large.Select((price, index) => Bar.Point(index, price)).ToArray(), new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(smallCounts.Primary);
        Assert.NotNull(largeCounts.Primary);
        int smallIndex = Array.IndexOf(Degree.SmallestToLargest, smallCounts.Primary.Degree);
        int largeIndex = Array.IndexOf(Degree.SmallestToLargest, largeCounts.Primary.Degree);
        Assert.True(largeIndex >= smallIndex + 1);
        Assert.True(DegreeMeasure.LargestPercent(largeCounts.Primary) > DegreeMeasure.LargestPercent(smallCounts.Primary) * 9);
    }

    [Fact]
    public void Degree_is_relative_to_the_anchor()
    {
        CountSet nestedCounts = ElliottWaveAnalyzer.Analyze(
            NestedImpulsePrices.Select((price, index) => Bar.Point(index, price)).ToArray(),
            new AnalysisRequest(3, 0.05, 400, 5, 3, "Primary"));
        Assert.NotNull(nestedCounts.Primary);
        Assert.Equal("Minuette", nestedCounts.Primary.Degree);
        Assert.All(nestedCounts.Primary.Children, child => Assert.Equal("Subminuette", child.Degree));
        Assert.Equal("Minuette", Degree.Child(Degree.Minute));
        Assert.Equal("Submicro", Degree.Child("Submicro"));

        CountSet clean = ElliottWaveAnalyzer.Analyze(
            new double[] { 100, 120, 110, 160, 145, 175 }.Select((price, index) => Bar.Point(index, price)).ToArray(),
            new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(clean.Primary);
        ChartScene scene = SceneBuilder.Build(clean.Primary, SceneOptions.LabelsOnly);
        Assert.Equal(["(i)", "(ii)", "(iii)"], scene.Labels.Select(label => label.Text).ToArray());

        CountSet nestedCount = ElliottWaveAnalyzer.Analyze(
            NestedImpulsePrices.Select((price, index) => Bar.Point(index, price)).ToArray(),
            new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(nestedCount.Primary);
        ChartScene nestedScene = SceneBuilder.Build(
            nestedCount.Primary,
            new SceneOptions(false, false, false, VisibleDegrees: new HashSet<string> { "Subminuette", "Minuette" }));
        Assert.Contains(nestedScene.Labels, label => label.Degree == "Minuette");
        Assert.Contains(nestedScene.Labels, label => label.Degree == "Subminuette");
        ChartScene childOnly = SceneBuilder.Build(
            nestedCount.Primary,
            new SceneOptions(false, false, false, VisibleDegrees: new HashSet<string> { "Subminuette" }));
        Assert.DoesNotContain(childOnly.Labels, label => label.Degree == "Minuette");
        Assert.Contains(childOnly.Labels, label => label.Degree == "Subminuette");
        Assert.NotEmpty(childOnly.Lines);

        Swing[] wPivots = [SwingAt(0, 100, SwingKind.Low), SwingAt(1, 140, SwingKind.High), SwingAt(2, 110, SwingKind.Low), SwingAt(3, 160, SwingKind.High)];
        Swing[] yPivots = [SwingAt(4, 120, SwingKind.Low), SwingAt(5, 170, SwingKind.High), SwingAt(6, 140, SwingKind.Low), SwingAt(7, 190, SwingKind.High)];
        Pattern w = PatternOf(PatternFamily.Zigzag, WaveDirection.Bullish, wPivots);
        Pattern y = PatternOf(PatternFamily.Zigzag, WaveDirection.Bullish, yPivots);
        Pattern combo = PatternOf(PatternFamily.DoubleZigzag, WaveDirection.Bullish, wPivots.Concat(yPivots).ToArray()) with { Children = [w, y] };
        Pattern labeled = DegreeMeasure.Assign(combo);
        Assert.Equal("Minuette", labeled.Degree);
        Assert.All(labeled.Children, child => Assert.Equal("Subminuette", child.Degree));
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
        Pattern later = PatternOf(
            PatternFamily.Zigzag,
            WaveDirection.Bullish,
            [SwingAt(5, 140, SwingKind.Low), SwingAt(6, 170, SwingKind.High), SwingAt(7, 150, SwingKind.Low), SwingAt(8, 180, SwingKind.High)]);
        Pattern combination = PatternOf(
            PatternFamily.DoubleThree,
            WaveDirection.Bearish,
            flat.Pivots.Concat(later.Pivots).ToArray()) with { Children = [flat, later] };
        Assert.True(Structure.Contained(WaveDirection.Bullish, origin.Price, flat.Origin, later.End, combination, Index));

        Pattern breached = PatternOf(PatternFamily.ExpandedFlat, WaveDirection.Bearish, [start, SwingAt(2, 80, SwingKind.Low), endB, endC]);
        Assert.False(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, breached, Index));

        Pattern zigzag = PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [start, endA, endB, endC]);
        Assert.False(Structure.MayPassOrigin(zigzag));
        Assert.False(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, zigzag, Index));

        Pattern late = PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [start, endA, SwingAt(9, 170, SwingKind.High), endC]);
        Assert.False(Structure.Contained(WaveDirection.Bullish, origin.Price, start, endC, late, Index));

        Pattern ordinary = PatternOf(
            PatternFamily.ExpandedFlat,
            WaveDirection.Bearish,
            [SwingAt(1, 150, SwingKind.High), SwingAt(2, 130, SwingKind.Low), SwingAt(3, 162, SwingKind.High), SwingAt(4, 110, SwingKind.Low)]);
        Assert.True(Structure.Contained(WaveDirection.Bullish, 100, ordinary.Origin, ordinary.End, ordinary, Index));

        Pattern extended = PatternOf(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            [
                SwingAt(0, 100, SwingKind.Low),
                SwingAt(1, 130, SwingKind.High),
                SwingAt(2, 110, SwingKind.Low),
                SwingAt(3, 180, SwingKind.High),
                SwingAt(4, 140, SwingKind.Low),
                SwingAt(5, 160, SwingKind.High),
            ]);
        Assert.True(Structure.Contained(WaveDirection.Bullish, 100, extended.Origin, extended.End, extended, Index));

        Pattern triangle = PatternOf(PatternFamily.ContractingTriangle, WaveDirection.Bullish, TrianglePivots());
        Assert.True(Structure.Contained(WaveDirection.Bullish, triangle.Origin.Price, triangle.Origin, triangle.End, triangle, Index));

        Pattern nested = LiveImpulseWithExpandedFlatWave2();
        Assert.Equal(PatternFamily.ExpandedFlat, nested.Children[1].Family);
    }

    [Fact]
    public void Search_depth_is_capped_at_five()
    {
        Assert.Equal(3, AnalysisRequest.Default.ClampedDepth);
        Assert.Equal(5, new AnalysisRequest(14, 1.5, 400, 5, 9).ClampedDepth);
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
        Assert.Contains(NestedSearch.SwingCapNotice, selection.Notice ?? "", StringComparison.Ordinal);
        ChartScene scene = SceneBuilder.Build(selection.Primary, new SceneOptions(false, false, true), notice: selection.Notice);
        Assert.Contains("Swing cap was hit.", scene.Reasoning, StringComparison.Ordinal);
        if (selection.Primary is not null)
            Assert.True(selection.Primary.Origin.BarIndex >= 6);

        Bar[] longer = LongSwingBars();
        AnalysisRun scales = ElliottWaveAnalyzer.Run(longer, new AnalysisRequest(14, 1.5, 2000, 5, 3, Degree.Minute));
        Assert.NotNull(scales.Scales);
        Assert.True(scales.Scales.Count > 1);
        for (int scale = 0; scale < scales.Scales.Count; scale++)
        {
            Assert.True(scales.Scales[scale].Count <= ImpulseScanner.DefaultMaxSwings);
            if (scale > 0 && scales.Scales[scale].Count == ImpulseScanner.DefaultMaxSwings)
                Assert.Contains(ElliottWaveAnalyzer.ScaleCapNotice(scale), scales.Counts.Notice ?? "", StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Long_series_keeps_a_swing_before_the_minor_cap()
    {
        Bar[] bars = LongSwingBars();
        var request = new AnalysisRequest(14, 1.5, 2000, 5, 3, Degree.Minute);
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        IReadOnlyList<Swing> minor = ElliottWaveAnalyzer.RetainRecent(run.Swings);
        Assert.True(run.Swings.Count > ImpulseScanner.DefaultMaxSwings);
        Assert.NotNull(run.Scales);
        int oldestKept = minor[0].BarIndex;
        HashSet<int> coarseBars = run.Scales.Skip(1).SelectMany(scale => scale).Select(swing => swing.BarIndex).ToHashSet();
        Swing older = Assert.Single(run.Swings.Where(swing => swing.BarIndex < oldestKept && coarseBars.Contains(swing.BarIndex)).Take(1));

        Assert.NotNull(run.Counts.Primary);
        bool olderEndpoint = EndpointBars(run.Counts.Primary).Any(bar => bar < oldestKept)
            || (run.Counts.Alternate is Pattern alternate && EndpointBars(alternate).Any(bar => bar < oldestKept))
            || (run.Counts.Context is Pattern context && EndpointBars(context).Any(bar => bar < oldestKept));
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = older.TimeUtc });
        Assert.DoesNotContain("outside the last 64 swings", pinned.Notice ?? "", StringComparison.Ordinal);
        Assert.NotNull(pinned.Primary);
        Assert.Equal(older.BarIndex, pinned.Primary.Origin.BarIndex);
        Assert.NotEqual("Unassigned", pinned.Primary.Degree);
        Assert.DoesNotContain("Showing Unassigned.", pinned.Notice ?? "", StringComparison.Ordinal);
        Assert.True(olderEndpoint || pinned.Primary.Origin.BarIndex < oldestKept);

        Swing later = run.Swings.Last(swing => swing.BarIndex < oldestKept && coarseBars.Contains(swing.BarIndex));
        CountSet laterPin = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = later.TimeUtc });
        Assert.NotNull(laterPin.Primary);
        Assert.Equal(later.BarIndex, laterPin.Primary.Origin.BarIndex);
        Assert.True(laterPin.Primary.End.BarIndex > oldestKept);
    }

    private static IEnumerable<int> EndpointBars(Pattern pattern)
    {
        yield return pattern.Origin.BarIndex;
        yield return pattern.End.BarIndex;
        foreach (Pattern child in pattern.Children)
        {
            foreach (int bar in EndpointBars(child))
                yield return bar;
        }
    }

    private static Bar[] LongSwingBars(int count = 2000)
    {
        var bars = new Bar[count];
        for (int i = 0; i < bars.Length; i++)
        {
            double price = 100 + Math.Sin(i / 3.0) * 8 + (i % 17) * 0.15;
            bars[i] = Bar.Point(i, price);
        }

        return bars;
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

        CountSet deeper = ElliottWaveAnalyzer.Analyze(
            NestedImpulsePrices.Select((price, index) => Bar.Point(index, price)).ToArray(),
            new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(deeper.Primary);
        Assert.NotEmpty(deeper.Primary.Children);
    }

    [Fact]
    public void Deepen_selected_wave_keeps_unrelated_pivots()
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
        var request = new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute);
        CountSet baseline = ElliottWaveAnalyzer.Analyze(bars, request);
        Assert.NotNull(baseline.Primary);
        Assert.NotEmpty(baseline.Primary.Children);
        Pattern selected = baseline.Primary;
        Pattern unrelatedChild = baseline.Primary.Children[0];
        int[] primaryPivots = baseline.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray();
        int[] unrelatedChildPivots = unrelatedChild.Pivots.Select(pivot => pivot.BarIndex).ToArray();
        int[]? alternatePivots = baseline.Alternate?.Pivots.Select(pivot => pivot.BarIndex).ToArray();
        int? alternateDepth = baseline.Alternate is Pattern alternateBaseline ? TreeDepth(alternateBaseline) : null;
        int selectedDepth = TreeDepth(selected);

        CountSet deepened = ElliottWaveAnalyzer.Analyze(
            bars,
            request with
            {
                DeepenOriginUtc = selected.Origin.TimeUtc,
                DeepenEndUtc = selected.End.TimeUtc,
                DeepenFamily = selected.Family,
            });

        Assert.NotNull(deepened.Primary);
        Assert.Equal(baseline.Primary.Family, deepened.Primary.Family);
        Assert.Equal(baseline.Primary.Origin.BarIndex, deepened.Primary.Origin.BarIndex);
        Assert.Equal(baseline.Primary.End.BarIndex, deepened.Primary.End.BarIndex);
        Assert.Equal(primaryPivots, deepened.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.True(TreeDepth(deepened.Primary) > selectedDepth);
        AssertSingleGuidelinePass(deepened.Primary);
        Assert.Equal(baseline.Primary.GuidelineDenominator, deepened.Primary.GuidelineDenominator);
        Assert.Equal(baseline.Primary.NormalizedScore, deepened.Primary.NormalizedScore);
        if (alternatePivots is not null)
        {
            Assert.NotNull(deepened.Alternate);
            Assert.Equal(alternatePivots, deepened.Alternate.Pivots.Select(pivot => pivot.BarIndex).ToArray());
            Assert.Equal(alternateDepth, TreeDepth(deepened.Alternate));
        }

        Pattern child = baseline.Primary.Children[1];
        CountSet deepenedChild = ElliottWaveAnalyzer.Analyze(
            bars,
            request with
            {
                DeepenOriginUtc = child.Origin.TimeUtc,
                DeepenEndUtc = child.End.TimeUtc,
                DeepenFamily = child.Family,
            });
        Assert.NotNull(deepenedChild.Primary);
        Assert.Equal(primaryPivots, deepenedChild.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Pattern sibling = deepenedChild.Primary.Children.Single(item =>
            item.Origin.BarIndex == unrelatedChild.Origin.BarIndex && item.End.BarIndex == unrelatedChild.End.BarIndex);
        Assert.Equal(unrelatedChildPivots, sibling.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Pattern deepenedSelected = deepenedChild.Primary.Children.Single(item =>
            item.Origin.BarIndex == child.Origin.BarIndex && item.End.BarIndex == child.End.BarIndex);
        Assert.True(TreeDepth(deepenedSelected) > TreeDepth(child));
        AssertSingleGuidelinePass(deepenedChild.Primary);
        Assert.Equal(1, deepenedChild.Primary.Fibs.Count(fib => fib.Name == "Fib cluster"));
        Assert.Equal(baseline.Primary.GuidelineDenominator, deepenedChild.Primary.GuidelineDenominator);
        Assert.Equal(baseline.Primary.NormalizedScore, deepenedChild.Primary.NormalizedScore);
        if (alternatePivots is not null)
        {
            Assert.NotNull(deepenedChild.Alternate);
            Assert.Equal(alternatePivots, deepenedChild.Alternate.Pivots.Select(pivot => pivot.BarIndex).ToArray());
            Assert.Equal(alternateDepth, TreeDepth(deepenedChild.Alternate));
        }

        var depth3 = new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute);
        CountSet nested = ElliottWaveAnalyzer.Analyze(bars, depth3);
        Assert.NotNull(nested.Primary);
        Assert.NotNull(nested.Alternate);
        Assert.Equal(PatternFamily.Impulse, nested.Primary.Family);
        Assert.Equal(0, nested.Primary.Origin.BarIndex);
        Assert.Equal(21, nested.Primary.End.BarIndex);
        Assert.Equal(PatternFamily.DoubleZigzag, nested.Alternate.Family);
        int nestedPrimaryDepth = TreeDepth(nested.Primary);
        int nestedAlternateDepth = TreeDepth(nested.Alternate);
        int[] nestedPrimaryPivots = nested.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray();
        int[] nestedAlternatePivots = nested.Alternate.Pivots.Select(pivot => pivot.BarIndex).ToArray();

        CountSet deepenedPrimary = ElliottWaveAnalyzer.Analyze(
            bars,
            depth3 with
            {
                DeepenOriginUtc = nested.Primary.Origin.TimeUtc,
                DeepenEndUtc = nested.Primary.End.TimeUtc,
                DeepenFamily = nested.Primary.Family,
            });
        Assert.NotNull(deepenedPrimary.Primary);
        Assert.NotNull(deepenedPrimary.Alternate);
        Assert.Equal(nestedPrimaryPivots, deepenedPrimary.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.Equal(nestedAlternatePivots, deepenedPrimary.Alternate.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.Equal(nestedAlternateDepth, TreeDepth(deepenedPrimary.Alternate));
        Assert.Equal(nestedPrimaryDepth, TreeDepth(deepenedPrimary.Primary));

        CountSet deepenedAlternate = ElliottWaveAnalyzer.Analyze(
            bars,
            depth3 with
            {
                DeepenOriginUtc = nested.Alternate.Origin.TimeUtc,
                DeepenEndUtc = nested.Alternate.End.TimeUtc,
                DeepenSlot = CountSlot.Alternate,
                DeepenFamily = nested.Alternate.Family,
            });
        Assert.NotNull(deepenedAlternate.Primary);
        Assert.NotNull(deepenedAlternate.Alternate);
        Assert.Equal(nestedPrimaryPivots, deepenedAlternate.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.Equal(nestedPrimaryDepth, TreeDepth(deepenedAlternate.Primary));
        Assert.Equal(nestedAlternatePivots, deepenedAlternate.Alternate.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.True(TreeDepth(deepenedAlternate.Alternate) > nestedAlternateDepth);
        AssertSingleGuidelinePass(deepenedAlternate.Alternate);
        Assert.Equal(nested.Alternate.GuidelineDenominator, deepenedAlternate.Alternate.GuidelineDenominator);
        Assert.Equal(nested.Alternate.NormalizedScore, deepenedAlternate.Alternate.NormalizedScore);

        var minorLegs = new AnalysisRequest(3, 0.25, 400, 5, 3, Degree.Minute);
        AnalysisRun minorRun = ElliottWaveAnalyzer.Run(bars, minorLegs);
        Assert.NotNull(minorRun.MajorSwings);
        var majorBars = minorRun.MajorSwings.Select(swing => swing.BarIndex).ToHashSet();
        Assert.DoesNotContain(14, majorBars);
        Assert.DoesNotContain(15, majorBars);
        Assert.NotNull(minorRun.Counts.Alternate);
        Pattern minorAlternate = minorRun.Counts.Alternate;
        Assert.Empty(minorAlternate.Children[1].Children);
        CountSet deepenedMinor = ElliottWaveAnalyzer.Analyze(
            bars,
            minorLegs with
            {
                DeepenOriginUtc = minorAlternate.Origin.TimeUtc,
                DeepenEndUtc = minorAlternate.End.TimeUtc,
                DeepenSlot = CountSlot.Alternate,
                DeepenFamily = minorAlternate.Family,
            });
        Assert.NotNull(deepenedMinor.Primary);
        Assert.NotNull(deepenedMinor.Alternate);
        Assert.Equal(
            minorRun.Counts.Primary!.Pivots.Select(pivot => pivot.BarIndex).ToArray(),
            deepenedMinor.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Pattern deepenedWave = deepenedMinor.Alternate.Children[1];
        Assert.True(deepenedWave.Children.Count > 0);
        Assert.Contains(
            deepenedWave.Children.SelectMany(child => child.Pivots),
            pivot => !majorBars.Contains(pivot.BarIndex));

        Bar[] earlier = bars.Take(12).ToArray();
        CountSet developing = ElliottWaveAnalyzer.Analyze(earlier, request);
        Assert.NotNull(developing.Primary);
        Assert.Equal(baseline.Primary.Family, developing.Primary.Family);
        Assert.Equal(baseline.Primary.Origin.BarIndex, developing.Primary.Origin.BarIndex);
        Assert.True(developing.Primary.End.BarIndex < baseline.Primary.End.BarIndex);
        CountSet rematched = ElliottWaveAnalyzer.Analyze(
            bars,
            request with
            {
                DeepenOriginUtc = developing.Primary.Origin.TimeUtc,
                DeepenEndUtc = developing.Primary.End.TimeUtc,
                DeepenFamily = developing.Primary.Family,
            });
        Assert.NotNull(rematched.Primary);
        Assert.Equal(primaryPivots, rematched.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.True(TreeDepth(rematched.Primary) > selectedDepth);
        if (alternatePivots is not null)
        {
            Assert.NotNull(rematched.Alternate);
            Assert.Equal(alternatePivots, rematched.Alternate.Pivots.Select(pivot => pivot.BarIndex).ToArray());
            Assert.Equal(alternateDepth, TreeDepth(rematched.Alternate));
        }
    }

    [Fact]
    [Trait("Category", "Perf")]
    public void Session_sized_window_meets_the_time_budget()
    {
        var bars = new Bar[2000];
        for (int i = 0; i < bars.Length; i++)
        {
            double price = 100 + Math.Sin(i / 3.0) * 8 + (i % 17) * 0.15;
            bars[i] = Bar.Point(i, price);
        }

        var session = new AnalysisRequest(14, 1.5, 2000, 5, 3, Degree.Minute);
        AssertBudget(bars, session, "2000 bars depth 3");

        Bar[] longer = LongSwingBars(5000);
        AssertBudget(longer, new AnalysisRequest(14, 1.5, 5000, 5, 3, Degree.Minute), "5000 bars depth 3");
        AssertBudget(longer, new AnalysisRequest(14, 1.5, 5000, 5, 4, Degree.Minute), "5000 bars depth 4");

        double logElapsed = TimeAnalyze(bars, session with { LogScale = true });
        Console.WriteLine($"DAY-11 2000 bars depth 3 log on: {logElapsed:0} ms");
        Assert.True(double.IsFinite(logElapsed));
        CountSet logCounts = ElliottWaveAnalyzer.Analyze(bars, session with { LogScale = true });
        Assert.NotNull(logCounts.Primary);
    }

    private static void AssertBudget(Bar[] bars, AnalysisRequest request, string label)
    {
        double first = TimeAnalyze(bars, request);
        Console.WriteLine($"DAY-11 {label}: {first:0} ms");
        if (first < 250)
            return;

        double second = TimeAnalyze(bars, request);
        Console.WriteLine($"DAY-11 {label} re-run: {second:0} ms");
        Assert.True(second < 250, $"{label} elapsed {first:0} ms, re-run {second:0} ms");
    }

    private static double TimeAnalyze(Bar[] bars, AnalysisRequest request)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        ElliottWaveAnalyzer.Analyze(bars, request);
        watch.Stop();
        return watch.Elapsed.TotalMilliseconds;
    }

    private static Pattern LiveImpulseWithExpandedFlatWave2()
    {
        Swing[] swings =
        [
            SwingAt(0, 100, SwingKind.Low),
            SwingAt(1, 160, SwingKind.High),
            SwingAt(2, 140, SwingKind.Low),
            SwingAt(3, 165, SwingKind.High),
            SwingAt(4, 120, SwingKind.Low),
            SwingAt(5, 220, SwingKind.High),
            SwingAt(6, 180, SwingKind.Low),
            SwingAt(7, 260, SwingKind.High),
        ];
        var offered = new List<Pattern>
        {
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[0], swings[1]]),
            PatternOf(PatternFamily.ExpandedFlat, WaveDirection.Bearish, [swings[1], swings[2], swings[3], swings[4]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[4], swings[5]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [swings[5], swings[6]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[6], swings[7]]),
        };
        return ImpulseBuiltFrom(swings, offered);
    }

    private static Pattern LiveImpulseWithTriangleWave4()
    {
        Swing[] trianglePivots =
        [
            SwingAt(3, 200, SwingKind.High),
            SwingAt(13, 150, SwingKind.Low),
            SwingAt(23, 190, SwingKind.High),
            SwingAt(33, 160, SwingKind.Low),
            SwingAt(43, 180, SwingKind.High),
            SwingAt(53, 170, SwingKind.Low),
        ];
        Pattern? triangle = Triangle.Classify(WaveDirection.Bearish, trianglePivots);
        Assert.NotNull(triangle);
        Swing[] swings =
        [
            SwingAt(0, 50, SwingKind.Low),
            SwingAt(1, 120, SwingKind.High),
            SwingAt(2, 80, SwingKind.Low),
            trianglePivots[0],
            trianglePivots[1],
            trianglePivots[2],
            trianglePivots[3],
            trianglePivots[4],
            trianglePivots[5],
            SwingAt(54, 220, SwingKind.High),
        ];
        var offered = new List<Pattern>
        {
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[0], swings[1]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [swings[1], swings[2]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [swings[2], swings[3]]),
            triangle,
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [trianglePivots[5], swings[^1]]),
        };
        return ImpulseBuiltFrom(swings, offered);
    }

    private static Pattern ImpulseBuiltFrom(Swing[] swings, List<Pattern> offered)
    {
        Bar[] bars = swings.Select(swing => Bar.Point(swing.BarIndex, swing.Price)).ToArray();
        Pattern? impulse = NestedSearch.Complete(bars, swings, offered, 2, Degree.Minute)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.Impulse && pattern.Children.Count == 5);
        Assert.NotNull(impulse);
        return impulse;
    }

    private static Pattern? NestedTripleZigzag(int depth, bool triangleOnFirstX = false, bool triangleOnFinalX = false)
    {
        Swing[] w =
        [
            SwingAt(0, 100, SwingKind.Low),
            SwingAt(1, 140, SwingKind.High),
            SwingAt(2, 110, SwingKind.Low),
            SwingAt(3, 160, SwingKind.High),
        ];
        Swing[] y =
        [
            SwingAt(4, 120, SwingKind.Low),
            SwingAt(5, 180, SwingKind.High),
            SwingAt(6, 145, SwingKind.Low),
            SwingAt(7, 200, SwingKind.High),
        ];
        Swing[] z =
        [
            SwingAt(8, 170, SwingKind.Low),
            SwingAt(9, 210, SwingKind.High),
            SwingAt(10, 185, SwingKind.Low),
            SwingAt(11, 230, SwingKind.High),
        ];
        Pattern waveW = PatternOf(PatternFamily.Zigzag, WaveDirection.Bullish, w);
        Pattern waveY = PatternOf(PatternFamily.Zigzag, WaveDirection.Bullish, y);
        Pattern waveZ = PatternOf(PatternFamily.Zigzag, WaveDirection.Bullish, z);
        var swings = new List<Swing>(w.Concat(y).Concat(z));
        var offered = new List<Pattern>
        {
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [w[0], w[1]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [w[1], w[2]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [w[2], w[3]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [y[0], y[1]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [y[1], y[2]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [y[2], y[3]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [z[0], z[1]]),
            PatternOf(PatternFamily.Zigzag, WaveDirection.Bearish, [z[1], z[2]]),
            PatternOf(PatternFamily.Impulse, WaveDirection.Bullish, [z[2], z[3]]),
            PatternOf(PatternFamily.TripleZigzag, WaveDirection.Bullish, w.Concat(y).Concat(z).ToArray()) with { Children = [waveW, waveY, waveZ] },
        };
        if (triangleOnFirstX)
            offered.Add(PatternOf(PatternFamily.ContractingTriangle, WaveDirection.Bearish, [w[3], y[0]]));
        if (triangleOnFinalX)
            offered.Add(PatternOf(PatternFamily.ContractingTriangle, WaveDirection.Bearish, [y[3], z[0]]));

        Bar[] bars = swings.Select(swing => Bar.Point(swing.BarIndex, swing.Price)).ToArray();
        return NestedSearch.Complete(bars, swings, offered, depth, Degree.Minute)
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.TripleZigzag && pattern.Children.Count == 3);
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

    private static void AssertSingleGuidelinePass(Pattern pattern)
    {
        Assert.True(pattern.Fibs.Count(fib => fib.Name == "Fib cluster") <= 1);
        Assert.True(pattern.Fibs.Count(fib => fib.Name == "Alternation of mode") <= 1);
        Assert.True(pattern.Fibs.Count(fib => fib.Name == "Prior fourth") <= 1);
        Assert.True(pattern.Fibs.Count(fib => fib.Name == "Corrective alternation") <= 1);
        Assert.True(pattern.Fibs.Count(fib => fib.Name == "Extended fifth retrace") <= 1);
        foreach (Pattern child in pattern.Children)
            AssertSingleGuidelinePass(child);
    }

    private static int TreeDepth(Pattern pattern)
    {
        int deepest = 1;
        foreach (Pattern child in pattern.Children)
            deepest = Math.Max(deepest, 1 + TreeDepth(child));
        return deepest;
    }

    private static Swing SwingAt(int bar, double price, SwingKind kind) =>
        new(bar, bar, DateTime.UnixEpoch.AddMinutes(bar), price, kind, false);

    private static int Index(Swing swing) => swing.Sequence;
}
