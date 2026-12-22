using Xunit;

namespace ElliottWave.Tests;

public class StrictProfileTests
{
    [Fact]
    public void Analysis_is_deterministic()
    {
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        CountSet first = ElliottWaveAnalyzer.Analyze(bars, request);
        CountSet second = ElliottWaveAnalyzer.Analyze(bars, request);
        Assert.Equal(first.Primary?.Family, second.Primary?.Family);
        Assert.Equal(first.Primary?.Origin.BarIndex, second.Primary?.Origin.BarIndex);
        Assert.Equal(first.Primary?.End.BarIndex, second.Primary?.End.BarIndex);
        Assert.Equal(first.Primary?.NormalizedScore, second.Primary?.NormalizedScore);
        Assert.Equal(first.Alternate?.Family, second.Alternate?.Family);
        Assert.Equal(first.Alternate?.Origin.BarIndex, second.Alternate?.Origin.BarIndex);
        Assert.Equal(first.Members.Select(member => member.Id).ToArray(), second.Members.Select(member => member.Id).ToArray());
    }

    [Fact]
    public void Default_profile_is_orthodox()
    {
        var request = new AnalysisRequest();
        Assert.Equal(AnalysisProfile.Orthodox, request.Profile);
        Assert.False(request.StrictS1);
        Assert.False(request.StrictS2);
        Assert.False(request.StrictS3);
        Assert.False(request.StrictS4);
        Assert.False(request.StrictS5);
    }

    [Fact]
    public void Strict_s1_drops_a_deep_wave4() =>
        Drops(Impulse(100, 130, 118, 178, 140, 200, truncated: false), request => request with { StrictS1 = true });

    [Fact]
    public void Strict_s2_drops_an_odd_wave2() =>
        Drops(Impulse(100, 140, 136, 200, 190, 230, truncated: false), request => request with { StrictS2 = true });

    [Fact]
    public void Strict_s3_drops_a_short_c() =>
        Drops(Zigzag(100, 120, 110, 115), request => request with { StrictS3 = true });

    [Fact]
    public void Strict_s4_drops_a_truncation() =>
        Drops(Impulse(100, 110, 104, 140, 130, 136, truncated: true), request => request with { StrictS4 = true });

    [Fact]
    public void Strict_s5_drops_a_short_wave3() =>
        Drops(Impulse(100, 120, 112, 142, 130, 160, truncated: false), request => request with { StrictS5 = true });

    [Fact]
    public void Strict_boundaries_stay()
    {
        var s1 = new AnalysisRequest { Profile = AnalysisProfile.Strict, StrictS1 = true };
        var s2 = new AnalysisRequest { Profile = AnalysisProfile.Strict, StrictS2 = true };
        var s5 = new AnalysisRequest { Profile = AnalysisProfile.Strict, StrictS5 = true };
        Assert.Single(StrictProfile.Apply([Impulse(100, 130, 118, 178, 148, 200, truncated: false)], s1));
        Assert.Single(StrictProfile.Apply([Impulse(10.00, 20.00, 16.18, 30.00, 28.00, 36.00, truncated: false)], s2));
        Assert.Single(StrictProfile.Apply([Impulse(10.00, 15.00, 11.07, 25.00, 23.00, 30.00, truncated: false)], s2));
        Assert.Single(StrictProfile.Apply([Impulse(10.00, 25.00, 18.00, 42.27, 38.00, 50.00, truncated: false)], s5));
    }

    [Fact]
    public void Strict_s1_drops_a_nested_deep_wave4()
    {
        double[] prices = [100, 130, 110, 170, 140, 190, 170, 180, 150, 180, 160, 250, 200, 300, 270, 285, 240, 280, 250, 360, 310, 400];
        Bar[] bars = prices.Select((price, index) => Bar.Point(index, price)).ToArray();
        var orthodox = new AnalysisRequest(3, 0.05, 5000, 5, 2);
        CountSet kept = ElliottWaveAnalyzer.Analyze(bars, orthodox);
        Assert.True(ContainsDeepWave4(kept.Primary) || ContainsDeepWave4(kept.Alternate));

        CountSet strict = ElliottWaveAnalyzer.Analyze(bars, orthodox with { Profile = AnalysisProfile.Strict, StrictS1 = true });
        Assert.False(ContainsDeepWave4(strict.Primary));
        Assert.False(ContainsDeepWave4(strict.Alternate));
    }

    [Fact]
    public void Strict_drops_a_parent_whose_child_fails()
    {
        Pattern child = Impulse(100, 130, 118, 178, 140, 200, truncated: false);
        Pattern parent = Zigzag(100, 200, 180, 220) with { Children = [child] };
        var strict = new AnalysisRequest { Profile = AnalysisProfile.Strict, StrictS1 = true };
        Assert.Single(StrictProfile.Apply([parent], new AnalysisRequest()));
        Assert.Empty(StrictProfile.Apply([parent], strict));
    }

    [Fact]
    public void Strict_with_every_switch_off_matches_orthodox()
    {
        Bar[] bars = [Bar.Point(0, 100), Bar.Point(1, 120), Bar.Point(2, 110), Bar.Point(3, 160), Bar.Point(4, 145), Bar.Point(5, 175)];
        var orthodox = new AnalysisRequest(3, 0.4, 50, 5, 1);
        var strict = orthodox with { Profile = AnalysisProfile.Strict };
        CountSet left = ElliottWaveAnalyzer.Analyze(bars, orthodox);
        CountSet right = ElliottWaveAnalyzer.Analyze(bars, strict);
        Assert.Equal(left.Primary?.Family, right.Primary?.Family);
        Assert.Equal(left.Primary?.Origin.BarIndex, right.Primary?.Origin.BarIndex);
        Assert.Equal(left.Alternate?.Family, right.Alternate?.Family);
    }

    [Fact]
    public void Catalog_ids_have_a_unique_test_name()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "rules.md"));
        string[] lines = File.ReadAllLines(path);
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith("| ID |", StringComparison.Ordinal) || !lines[i].Contains("| Status |", StringComparison.Ordinal))
                continue;
            string[] header = Cells(lines[i]);
            int status = Array.IndexOf(header, "Status");
            int test = Array.IndexOf(header, "Test");
            Assert.True(status >= 0 && test >= 0);
            for (int row = i + 2; row < lines.Length && lines[row].StartsWith("|", StringComparison.Ordinal); row++)
            {
                string[] cells = Cells(lines[row]);
                string name = cells[test].Trim().Trim('`');
                Assert.False(string.IsNullOrWhiteSpace(name));
                Assert.True(names.Add(name), name);
                Assert.Equal("Implemented", cells[status].Trim());
            }
        }

        Assert.Contains("Strict_s4_drops_a_truncation", names);
    }

    private static bool ContainsDeepWave4(Pattern? pattern)
    {
        if (pattern is null)
            return false;
        if (pattern.Family == PatternFamily.Impulse && pattern.Pivots.Count >= 5)
        {
            int sign = pattern.Direction == WaveDirection.Bullish ? 1 : -1;
            double wave3 = (pattern.Pivots[3].Price - pattern.Pivots[2].Price) * sign;
            double retrace = (pattern.Pivots[3].Price - pattern.Pivots[4].Price) * sign;
            if (wave3 > 0 && retrace / wave3 > 0.5)
                return true;
        }

        return pattern.Children.Any(ContainsDeepWave4);
    }

    private static void Drops(Pattern pattern, Func<AnalysisRequest, AnalysisRequest> arm)
    {
        var orthodox = new AnalysisRequest { Profile = AnalysisProfile.Orthodox, StrictS1 = true, StrictS2 = true, StrictS3 = true, StrictS4 = true, StrictS5 = true };
        var strict = arm(new AnalysisRequest { Profile = AnalysisProfile.Strict });
        Assert.Single(StrictProfile.Apply([pattern], orthodox));
        Assert.Empty(StrictProfile.Apply([pattern], strict));
        Assert.Single(StrictProfile.Apply([pattern], new AnalysisRequest { Profile = AnalysisProfile.Strict }));
    }

    private static string[] Cells(string line) =>
        line.Split('|', StringSplitOptions.TrimEntries).Where(cell => cell.Length > 0).ToArray();

    private static Pattern Impulse(double a, double b, double c, double d, double e, double f, bool truncated) =>
        PatternOf(PatternFamily.Impulse, truncated, a, b, c, d, e, f);

    private static Pattern Zigzag(params double[] prices) =>
        PatternOf(PatternFamily.Zigzag, false, prices);

    private static Pattern PatternOf(PatternFamily family, bool truncated, params double[] prices)
    {
        Swing[] pivots = prices.Select((price, index) => new Swing(
            index,
            index,
            DateTime.UnixEpoch.AddMinutes(index),
            price,
            index % 2 == 0 ? SwingKind.Low : SwingKind.High,
            false)).ToArray();
        return new Pattern(
            family,
            WaveDirection.Bullish,
            Degree.Minute,
            pivots,
            [],
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            truncated,
            1,
            1,
            double.NaN,
            "",
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
    }
}
