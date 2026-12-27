using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// Locks the current learner reading. A later learner pull request may change
/// only the assertion named in the comment on that test.
/// </summary>
[Collection("SharedCounts")]
public class LearnerLockTests
{
    // L-06 keeps the default-scene assertion. No later learner pull request may change the fib labels.
    [Fact]
    public void Default_scene_omits_fibs_and_targets()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(CleanImpulse), Depth1());
        Assert.NotNull(counts.Primary);

        ChartScene hidden = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, false, ShowTargets: false));
        Assert.DoesNotContain(hidden.Lines, line => line.Kind == StrokeKind.Fibonacci);
        Assert.DoesNotContain(hidden.Lines, line => line.Kind == StrokeKind.Target);

        ChartScene shown = SceneBuilder.Build(counts.Primary, new SceneOptions(true, false, false));
        string[] labels = shown.Lines.Where(line => line.Kind == StrokeKind.Fibonacci).Select(line => line.Label).ToArray();
        Assert.Equal(2, labels.Length);
        Assert.Contains("Wave 2 of wave 1 0.382", labels);
        Assert.Contains("Wave 3 extension of wave 1 0.618", labels);
    }

    // No later learner pull request may change these sentences.
    [Fact]
    public void Narrative_sentences_are_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());
        Assert.NotNull(counts.Primary);

        IReadOnlyList<string> sentences = CountNarrative.Sentences(counts, CountSlot.Primary);
        Assert.Equal(
            [
                "Proposal. Preferred reading: Subminuette barrier triangle, bullish, phase Complete.",
                "Alternate reading: Subminuette barrier triangle, bullish, phase Complete.",
                "Invalidation 262.5: B-D boundary.",
                "Next: the pattern is complete, and the next structure is a bearish motive wave in the direction of the larger trend.",
            ],
            sentences);
    }

    // L-03 may allow the three learner rows after the Series row. The Hard-row assertion stays.
    [Fact]
    public void Panel_rows_keep_the_checklist()
    {
        SharedCounts.Clear();
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());
        Assert.NotNull(counts.Primary);
        SharedCounts.Publish("TEST", "1m", counts, CountSlot.Primary);
        SharedCount shared = SharedCounts.Read("TEST", "1m")!;
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(shared);
        IReadOnlyList<string> sentences = CountNarrative.Sentences(counts, CountSlot.Primary);

        Assert.Equal(sentences, rows.Take(4).Select(row => row.Text));
        Assert.All(rows.Take(4), row => Assert.Equal("Narrative", row.Kind));
        Assert.Equal("Series", rows[4].Kind);
        Assert.Equal("Proposal TEST 1m", rows[4].Text);
        int phase = rows.ToList().FindIndex(row => row.Kind == "Phase");
        Assert.True(phase > 4);
        Assert.All(rows.Skip(5).Take(phase - 5), row => Assert.Equal("SummaryDegree", row.Kind));
        Assert.Equal("LearnerInvalidation", rows[phase + 1].Kind);
        Assert.Equal("NextWave", rows[phase + 2].Kind);

        string[] hard = rows.Where(row => row.Kind == "Hard").Select(row => row.Text).ToArray();
        string[] expected = counts.Primary.Rules
            .Where(rule => rule.Required)
            .Select(rule => rule.Rule + (rule.Passed ? " pass" : " fail"))
            .ToArray();
        Assert.Equal(expected, hard);
        Assert.Contains("BarrierTriangle pass", hard);
        Assert.Contains(rows, row => row.Kind == "Invalidation" && row.Text.Contains("262.5", StringComparison.Ordinal));
    }

    // No later learner pull request may change the blank-panel binding or the missing sentence.
    [Fact]
    public void Blank_panel_reads_the_only_published_chart()
    {
        SharedCounts.Clear();
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(DeclineThenCorrection), Depth1());
        SharedCounts.Publish("TEST", "1m", counts, CountSlot.Primary);
        SharedCount? only = SharedCounts.Read("", "");
        Assert.NotNull(only);
        Assert.Equal("TEST", only.Symbol);
        Assert.Equal("1m", only.Period);

        SharedCounts.Publish("OTHER", "1m", counts, CountSlot.Primary);
        Assert.Null(SharedCounts.Read("", ""));
        Assert.Equal("Set the symbol and period. More than one chart is published.", SharedCounts.Missing("", ""));
    }

    // No later learner pull request may change these NestedImpulse scene counts.
    [Fact]
    public void Nested_impulse_default_scene_stays_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context, counts: counts);
        Assert.Equal(26, scene.Lines.Count(line => line.Kind == StrokeKind.Impulse));
        Assert.Equal(34, scene.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.Equal(26, scene.Labels.Count);
        Assert.Contains(scene.Lines, line => line.Kind == StrokeKind.Invalidation);
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] DeclineThenCorrection = [400, 340, 370, 280, 310, 240, 280, 255, 300];

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static SceneOptions Intraday() =>
        new(false, true, false, ShowInvalidation: true, ShowTargets: false, VisibleDegrees: new HashSet<string> { "Subminuette", "Minuette", "Minute" }, ShowContext: true);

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
