using Xunit;

namespace ElliottWave.Tests;

public class TriangleTests
{
    [Fact]
    public void Triangle_position_matches_the_table()
    {
        Assert.True(PatternPositions.TriangleAllowed(WaveSlot.Wave4));
        Assert.True(PatternPositions.TriangleAllowed(WaveSlot.WaveB));
        Assert.True(PatternPositions.TriangleAllowed(WaveSlot.FinalX));
        Assert.True(PatternPositions.TriangleAllowed(WaveSlot.LastActionary));
        Assert.False(PatternPositions.TriangleAllowed(WaveSlot.Wave2));
        Assert.True(PatternPositions.LeadingDiagonalAllowed(WaveSlot.Wave1));
        Assert.True(PatternPositions.LeadingDiagonalAllowed(WaveSlot.WaveA));
        Assert.True(PatternPositions.EndingDiagonalAllowed(WaveSlot.Wave5));
        Assert.True(PatternPositions.EndingDiagonalAllowed(WaveSlot.WaveC));
        Assert.False(PatternPositions.EndingDiagonalAllowed(WaveSlot.Wave2));
    }

    [Fact]
    public void Contracting_triangle_converges()
    {
        Pattern? triangle = Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 90, SwingKind.Low),
            (10, 140, SwingKind.High),
            (20, 100, SwingKind.Low),
            (30, 120, SwingKind.High),
            (32, 116, SwingKind.Low),
            (40, 118, SwingKind.High)));

        Assert.NotNull(triangle);
        Assert.Equal(PatternFamily.ContractingTriangle, triangle.Family);
        Assert.False(triangle.Running);
        ChartScene scene = SceneBuilder.Build(triangle, new SceneOptions(false, true, false));
        Assert.Contains(scene.Lines, line => line.Kind == StrokeKind.Channel && line.Label == "A-C");
        Assert.Contains(scene.Lines, line => line.Kind == StrokeKind.Channel && line.Label == "B-D");
        Assert.Contains(scene.Labels, label => label.Text == "(E)");

        Assert.Null(Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 90, SwingKind.Low),
            (10, 120, SwingKind.High),
            (20, 100, SwingKind.Low),
            (30, 140, SwingKind.High),
            (32, 116, SwingKind.Low),
            (40, 150, SwingKind.High))));
        Assert.Null(Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 124, SwingKind.High),
            (4, 104, SwingKind.Low),
            (5, 110, SwingKind.High))));
        Assert.Null(Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 124, SwingKind.High),
            (4, 96, SwingKind.Low),
            (5, 110, SwingKind.High))));
        Assert.Null(Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 120, SwingKind.High),
            (4, 100, SwingKind.Low),
            (5, 110, SwingKind.High))));
    }

    [Fact]
    public void Barrier_triangle_has_one_horizontal_side()
    {
        Pattern? barrier = Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 90, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 128, SwingKind.High),
            (4, 115, SwingKind.Low),
            (5, 120, SwingKind.High)));

        Assert.NotNull(barrier);
        Assert.Equal(PatternFamily.BarrierTriangle, barrier.Family);

        Pattern? bothFlat = Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 90, SwingKind.Low),
            (1, 120, SwingKind.High),
            (2, 100, SwingKind.Low),
            (3, 119, SwingKind.High),
            (4, 101, SwingKind.Low),
            (5, 110, SwingKind.High)));

        Assert.NotNull(bothFlat);
        Assert.Equal(PatternFamily.ContractingTriangle, bothFlat.Family);
    }

    [Fact]
    public void Expanding_triangle_diverges()
    {
        Pattern? triangle = Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 70, SwingKind.Low),
            (10, 120, SwingKind.High),
            (12, 76, SwingKind.Low),
            (14, 128, SwingKind.High),
            (16, 68, SwingKind.Low),
            (18, 136, SwingKind.High)));

        Assert.NotNull(triangle);
        Assert.Equal(PatternFamily.ExpandingTriangle, triangle.Family);
        Assert.False(triangle.Running);
    }

    [Fact]
    public void Running_triangle_b_exceeds_the_origin()
    {
        Pattern? running = Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 90, SwingKind.Low),
            (10, 140, SwingKind.High),
            (20, 80, SwingKind.Low),
            (30, 120, SwingKind.High),
            (32, 100, SwingKind.Low),
            (40, 118, SwingKind.High)));

        Assert.NotNull(running);
        Assert.Equal(PatternFamily.ContractingTriangle, running.Family);
        Assert.True(running.Running);
        Assert.Contains("running", SceneBuilder.Describe(running), StringComparison.Ordinal);

        Pattern? touch = Triangle.Classify(WaveDirection.Bullish, Six(
            (0, 100, SwingKind.Low),
            (10, 140, SwingKind.High),
            (20, 100, SwingKind.Low),
            (30, 120, SwingKind.High),
            (32, 116, SwingKind.Low),
            (40, 118, SwingKind.High)));

        Assert.NotNull(touch);
        Assert.False(touch.Running);
    }

    [Fact]
    public void Double_three_is_sideways_wxy()
    {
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

        Pattern? count = TriangleScanner.Find(Swings(raw), 5, CorrectiveScanner.Find(Bars(raw), Swings(raw), 5))
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.DoubleThree);

        Assert.NotNull(count);
        Assert.Equal(158, count.End.Price);
        ChartScene scene = SceneBuilder.Build(count, SceneOptions.LabelsOnly);
        Assert.Contains(scene.Labels, label => label.Text == "(W)");
        Assert.Contains(scene.Labels, label => label.Text == "(Y)");

        (int Bar, double Price, SwingKind Kind)[] withTriangle =
        [
            (0, 100, SwingKind.Low),
            (1, 150, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 170, SwingKind.High),
            (4, 90, SwingKind.Low),
            (14, 140, SwingKind.High),
            (24, 100, SwingKind.Low),
            (34, 120, SwingKind.High),
            (36, 116, SwingKind.Low),
            (44, 118, SwingKind.High),
        ];
        Pattern? joined = TriangleScanner.Find(Swings(withTriangle), 5, CorrectiveScanner.Find(Bars(withTriangle), Swings(withTriangle), 5))
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.DoubleThree && pattern.End.Price == 118);
        Assert.NotNull(joined);
        ChartScene channels = SceneBuilder.Build(joined, new SceneOptions(false, true, false));
        Assert.Contains(channels.Lines, line => line.Label == "A-C");
        Assert.Contains(channels.Lines, line => line.Label == "B-D");
    }

    [Fact]
    public void Triple_three_is_wxyxz()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 160, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 170, SwingKind.High),
            (4, 150, SwingKind.Low),
            (5, 165, SwingKind.High),
            (6, 155, SwingKind.Low),
            (7, 168, SwingKind.High),
            (8, 160, SwingKind.Low),
            (9, 166, SwingKind.High),
            (10, 162, SwingKind.Low),
            (11, 169, SwingKind.High),
        ];

        Pattern? count = TriangleScanner.Find(Swings(raw), 5, CorrectiveScanner.Find(Bars(raw), Swings(raw), 5))
            .FirstOrDefault(pattern => pattern.Family == PatternFamily.TripleThree && pattern.End.Price == 169);

        Assert.NotNull(count);
        Assert.Equal(3, count.Children.Count);

        (int Bar, double Price, SwingKind Kind)[] returned =
        [
            (0, 100, SwingKind.Low),
            (1, 160, SwingKind.High),
            (2, 120, SwingKind.Low),
            (3, 180, SwingKind.High),
            (4, 150, SwingKind.Low),
            (5, 200, SwingKind.High),
            (6, 170, SwingKind.Low),
            (7, 210, SwingKind.High),
            (8, 160, SwingKind.Low),
            (9, 175, SwingKind.High),
            (10, 165, SwingKind.Low),
            (11, 170, SwingKind.High),
        ];
        Assert.Contains(
            TriangleScanner.Find(Swings(returned), 5, CorrectiveScanner.Find(Bars(returned), Swings(returned), 5)),
            pattern => pattern.Family == PatternFamily.TripleThree && pattern.End.Price == 170);
    }

    [Fact]
    public void Combination_has_at_most_one_triangle()
    {
        Pattern zigzag = Zigzag(0, 100, 130, 110, 140);
        Pattern another = Zigzag(4, 120, 150, 130, 145);
        Pattern triangle = Triangle.Classify(WaveDirection.Bullish, Six(
            (4, 120, SwingKind.Low),
            (5, 150, SwingKind.High),
            (6, 130, SwingKind.Low),
            (7, 145, SwingKind.High),
            (8, 135, SwingKind.Low),
            (9, 142, SwingKind.High)))!;
        Pattern lateTriangle = Triangle.Classify(WaveDirection.Bullish, Six(
            (8, 120, SwingKind.Low),
            (9, 150, SwingKind.High),
            (10, 130, SwingKind.Low),
            (11, 145, SwingKind.High),
            (12, 135, SwingKind.Low),
            (13, 142, SwingKind.High)))!;

        Assert.NotNull(triangle);
        Assert.True(PatternPositions.CombinationAllows([zigzag, triangle], null));
        Assert.False(PatternPositions.CombinationAllows([triangle, zigzag], null));
        Assert.False(PatternPositions.CombinationAllows([triangle, lateTriangle], null));
        Assert.True(PatternPositions.CombinationAllows([zigzag, another], triangle));
        Assert.False(PatternPositions.CombinationAllows([zigzag, triangle], lateTriangle));
    }

    [Fact]
    public void Directional_two_zigzags_are_not_a_double_three()
    {
        (int Bar, double Price, SwingKind Kind)[] raw =
        [
            (0, 100, SwingKind.Low),
            (1, 130, SwingKind.High),
            (2, 110, SwingKind.Low),
            (3, 150, SwingKind.High),
            (4, 120, SwingKind.Low),
            (5, 160, SwingKind.High),
            (6, 140, SwingKind.Low),
            (7, 180, SwingKind.High),
        ];
        Swing[] swings = Swings(raw);
        List<Pattern> correctives = CorrectiveScanner.Find(Bars(raw), swings, 5);
        List<Pattern> found = TriangleScanner.Find(swings, 5, correctives);

        Assert.Contains(correctives, pattern => pattern.Family == PatternFamily.DoubleZigzag && pattern.End.Price == 180);
        Assert.DoesNotContain(found, pattern => pattern.Family == PatternFamily.DoubleThree);
    }

    [Fact]
    public void Pr03_zigzag_still_counts()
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
        found.AddRange(TriangleScanner.Find(swings, 5, found));

        Assert.Equal(PatternFamily.Impulse, PatternRank.Choose(found).Primary!.Family);
    }

    private static Pattern Zigzag(int bar, double origin, double a, double b, double c) =>
        Corrective.Monowaves(WaveDirection.Bullish, Four(
            (bar, origin, SwingKind.Low),
            (bar + 1, a, SwingKind.High),
            (bar + 2, b, SwingKind.Low),
            (bar + 3, c, SwingKind.High))).Single(pattern => pattern.Family == PatternFamily.Zigzag);

    private static Swing[] Six(params (int Bar, double Price, SwingKind Kind)[] pivots) => Swings(pivots);

    private static Swing[] Four(params (int Bar, double Price, SwingKind Kind)[] pivots) => Swings(pivots);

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
