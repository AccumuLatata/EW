using System.Globalization;
using Xunit;

namespace ElliottWave.Tests;

public class NarrativeTests
{
    [Fact]
    public void Narrative_names_primary_alternate_invalidation_and_next_wave()
    {
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        Assert.NotNull(cache.Counts.Primary);

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, true));
        string text = scene.Reasoning ?? "";
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary);
        Assert.Contains(sentences[0], text, StringComparison.Ordinal);
        Assert.Contains(FamilyWords(cache.Counts.Primary.Family), sentences[0], StringComparison.Ordinal);
        if (cache.Counts.Alternate is Pattern alternate)
            Assert.Contains(FamilyWords(alternate.Family), text, StringComparison.Ordinal);
        else
            Assert.Contains("No diverse alternate", text, StringComparison.Ordinal);
        Assert.Contains(cache.Counts.Primary.InvalidationPrice.ToString("0.########", CultureInfo.InvariantCulture), text, StringComparison.Ordinal);
        Assert.Contains("next", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Chart_always_shows_reading_invalidation_and_next()
    {
        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("CountNarrative.Sentences", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("scene.Reasoning", indicator, StringComparison.Ordinal);
        Assert.Contains("sentences[0], sentences[2], sentences[3]", indicator, StringComparison.Ordinal);
        Assert.Contains("ShowReasoning", indicator, StringComparison.Ordinal);
        Assert.Contains("string.Join(\"\\n\", sentences)", indicator, StringComparison.Ordinal);
        Assert.Contains("if (ShowReading)", indicator, StringComparison.Ordinal);
    }

    [Fact]
    public void Show_reading_defaults_on_and_hides_the_right_hand_block()
    {
        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("[InputParameter(\"Show reading\", 39)]", indicator, StringComparison.Ordinal);
        Assert.Contains("public bool ShowReading { get; set; } = true;", indicator, StringComparison.Ordinal);
        Assert.Contains("if (ShowReading)", indicator, StringComparison.Ordinal);
        Assert.Contains("{ShowReading}|{ShowReasoning}", indicator, StringComparison.Ordinal);
        int signature = indicator.IndexOf("AnalysisSignature.Build", StringComparison.Ordinal);
        int display = indicator.IndexOf("string display =", StringComparison.Ordinal);
        Assert.True(signature >= 0 && display > signature);
        Assert.DoesNotContain("ShowReading", indicator[signature..display], StringComparison.Ordinal);
        Assert.Contains("DrawPlate(graphics, font, area, status, textY)", indicator, StringComparison.Ordinal);
        Assert.Contains("DrawLegend(graphics, font, area, scene, painted, textY + 4)", indicator, StringComparison.Ordinal);
        Assert.Contains("DrawPlate(graphics, font, area, reading, textY + 4)", indicator, StringComparison.Ordinal);
        int hover = indicator.IndexOf("DrawHover(graphics, converter, window, hoverLabels, hoverLines);", StringComparison.Ordinal);
        int gate = indicator.IndexOf("if (ShowReading)", hover, StringComparison.Ordinal);
        int status = indicator.IndexOf("DrawPlate(graphics, font, area, status, textY)", hover, StringComparison.Ordinal);
        Assert.True(hover >= 0 && gate > hover && status > gate);
    }

    [Fact]
    public void Chart_reasoning_stays_in_the_scene()
    {
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        Assert.NotNull(cache.Counts.Primary);

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, true));
        string text = scene.Reasoning ?? "";
        string describe = SceneBuilder.Describe(cache.Counts.Primary);
        Assert.Contains("guideline score", describe, StringComparison.Ordinal);
        Assert.Contains("Invalidation", describe, StringComparison.Ordinal);
        Assert.Contains(describe, text, StringComparison.Ordinal);
        foreach (string sentence in CountNarrative.Sentences(cache.Counts, CountSlot.Primary))
            Assert.Contains(sentence, text, StringComparison.Ordinal);

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("CountNarrative.Sentences", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("scene.Reasoning", indicator, StringComparison.Ordinal);
        Assert.Contains("labels capped", indicator, StringComparison.Ordinal);
        Assert.Contains("labels hidden", indicator, StringComparison.Ordinal);
    }

    [Fact]
    public void Alternate_slot_does_not_call_the_alternate_preferred()
    {
        Bar[] bars = Points([100, 120, 110, 160, 145, 175]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        Assert.NotNull(cache.Counts.Alternate);

        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Alternate);
        Assert.StartsWith("Alternate reading:", sentences[0], StringComparison.Ordinal);
        Assert.StartsWith("Primary reading:", sentences[1], StringComparison.Ordinal);
        Assert.DoesNotContain("Preferred reading:", sentences[0], StringComparison.Ordinal);

        ChartScene scene = cache.Scene(CountSlot.Alternate, new SceneOptions(false, false, true));
        Assert.Contains(sentences[0], scene.Reasoning ?? "", StringComparison.Ordinal);
        Assert.Contains(sentences[1], scene.Reasoning ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Developing_flat_does_not_expect_wave_d()
    {
        DateTime end = DateTime.UnixEpoch.AddMinutes(3);
        var flat = new Pattern(
            PatternFamily.RegularFlat,
            WaveDirection.Bullish,
            Degree.Minute,
            [
                new Swing(0, 0, DateTime.UnixEpoch, 100, SwingKind.Low, false),
                new Swing(1, 1, DateTime.UnixEpoch.AddMinutes(1), 120, SwingKind.High, false),
                new Swing(2, 2, DateTime.UnixEpoch.AddMinutes(2), 102, SwingKind.Low, false),
                new Swing(3, 3, end, 118, SwingKind.High, true),
            ],
            [],
            PatternPhase.WaveC,
            PivotStatus.Developing,
            false,
            1,
            1,
            double.NaN,
            "",
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
        var counts = new CountSet(flat, null);
        string next = CountNarrative.Sentences(counts, CountSlot.Primary)[3];
        Assert.Equal("Next: the end of wave C.", next);
    }

    [Fact]
    public void Combination_wave_c_expects_the_next_leg_wave()
    {
        Bar[] bars = Points([100, 130, 110, 140, 115, 150]);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternPhase.WaveC, counts.Primary.Phase);
        Assert.True(counts.Primary.Family is PatternFamily.DoubleZigzag or PatternFamily.DoubleThree);
        string next = CountNarrative.Sentences(counts, CountSlot.Primary)[3];
        Assert.Equal("Next: wave B of the unfinished last leg.", next);
    }

    [Fact]
    public void Panel_learner_rows_follow_the_narrative()
    {
        SharedCounts.Clear();
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute));
        Assert.NotNull(counts.Primary);
        SharedCounts.Publish("TEST", "1m", counts, CountSlot.Primary);
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        IReadOnlyList<string> sentences = CountNarrative.Sentences(counts, CountSlot.Primary);

        Assert.Equal("Series", rows[4].Kind);
        Assert.Equal("Phase", rows[5].Kind);
        Assert.Contains(counts.Primary.Family.ToString(), rows[5].Text, StringComparison.Ordinal);
        Assert.Contains(counts.Primary.Degree, rows[5].Text, StringComparison.Ordinal);
        Assert.Contains(counts.Primary.Phase.ToString(), rows[5].Text, StringComparison.Ordinal);
        Assert.Equal("LearnerInvalidation", rows[6].Kind);
        Assert.Contains("262.5", rows[6].Text, StringComparison.Ordinal);
        Assert.Equal("NextWave", rows[7].Kind);
        Assert.Equal(sentences[3], rows[7].Text);
        Assert.Equal("Summary", rows[8].Kind);
    }

    [Fact]
    public void Panel_matches_the_chart_narrative()
    {
        SharedCounts.Clear();
        Bar[] bars = Points([400, 340, 370, 280, 310, 240, 280, 255, 300]);
        var cache = new AnalysisCache();
        cache.OnBarClose(bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute), "TEST", "1m");
        string format = PriceText.Format(0.01);
        SharedCounts.Publish("TEST", "1m", cache.Counts, CountSlot.Primary, cache.LastAtr, format);

        ChartScene scene = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, true, PriceFormat: format));
        IReadOnlyList<string> sentences = CountNarrative.Sentences(cache.Counts, CountSlot.Primary, format);
        IReadOnlyList<PanelRow> rows = PanelChecklist.Rows(SharedCounts.Read("TEST", "1m")!);
        string[] panel = rows.Where(row => row.Kind == "Narrative").Select(row => row.Text).ToArray();

        Assert.Equal(4, sentences.Count);
        Assert.Equal(sentences, panel);
        foreach (string sentence in sentences)
            Assert.Contains(sentence, scene.Reasoning ?? "", StringComparison.Ordinal);
    }

    private static string FamilyWords(PatternFamily family) => family switch
    {
        PatternFamily.BarrierTriangle => "barrier triangle",
        PatternFamily.DoubleZigzag => "double zigzag",
        PatternFamily.TripleZigzag => "triple zigzag",
        PatternFamily.ContractingTriangle => "contracting triangle",
        PatternFamily.ExpandingTriangle => "expanding triangle",
        PatternFamily.ContractingDiagonal => "contracting diagonal",
        PatternFamily.ExpandingDiagonal => "expanding diagonal",
        PatternFamily.RegularFlat => "regular flat",
        PatternFamily.ExpandedFlat => "expanded flat",
        PatternFamily.RunningFlat => "running flat",
        PatternFamily.DoubleThree => "double three",
        PatternFamily.TripleThree => "triple three",
        _ => family.ToString().ToLowerInvariant(),
    };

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
