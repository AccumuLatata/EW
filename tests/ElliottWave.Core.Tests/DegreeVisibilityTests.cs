using Xunit;

namespace ElliottWave.Tests;

public class DegreeVisibilityTests
{
    [Fact]
    public void Counted_degree_turns_on_while_follow_is_on()
    {
        DegreeVisibility resolved = ChartPresets.ResolveVisibility(
            null,
            null,
            ChartPresets.IntradayVisible,
            IntradayChecks(),
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Submicro"));

        Assert.True(resolved.FollowShown);
        Assert.Contains("Submicro", ChartPresets.Parse(resolved.Text));
        Assert.Contains("Minute", ChartPresets.Parse(resolved.Text));
    }

    [Fact]
    public void Turning_off_a_counted_degree_stops_following()
    {
        DegreeVisibility shown = ChartPresets.ResolveVisibility(
            null,
            null,
            ChartPresets.IntradayVisible,
            IntradayChecks(),
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Submicro"));

        Dictionary<string, bool> checks = Checks(shown.Text);
        checks["Submicro"] = false;
        DegreeVisibility hidden = ChartPresets.ResolveVisibility(
            shown.Text,
            shown.Text,
            shown.Text,
            checks,
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Submicro"));

        Assert.False(hidden.FollowShown);
        Assert.DoesNotContain("Submicro", ChartPresets.Parse(hidden.Text));
        Assert.Contains("Minute", ChartPresets.Parse(hidden.Text));
    }

    [Fact]
    public void Saved_chart_still_shows_the_counted_degree()
    {
        DegreeVisibility resolved = ChartPresets.ResolveVisibility(
            null,
            null,
            ChartPresets.IntradayVisible,
            IntradayChecks(),
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Micro"));

        Assert.Contains("Micro", ChartPresets.Parse(resolved.Text));
    }

    [Fact]
    public void Saved_visible_degrees_still_load()
    {
        DegreeVisibility resolved = ChartPresets.ResolveVisibility(
            null,
            null,
            "Micro, Minuette",
            IntradayChecks(),
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Submicro"));

        Assert.Equal("Micro, Minuette", resolved.Text);
        Assert.False(resolved.FollowShown);
    }

    [Fact]
    public void Checkbox_edit_before_the_first_apply_is_kept()
    {
        Dictionary<string, bool> checks = IntradayChecks();
        checks["Minute"] = false;
        DegreeVisibility resolved = ChartPresets.ResolveVisibility(
            null,
            null,
            ChartPresets.IntradayVisible,
            checks,
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Minute"));

        Assert.False(resolved.FollowShown);
        Assert.DoesNotContain("Minute", ChartPresets.Parse(resolved.Text));
    }

    [Fact]
    public void Hiding_a_degree_before_a_count_exists_stays_hidden()
    {
        Dictionary<string, bool> checks = IntradayChecks();
        checks["Subminuette"] = false;
        DegreeVisibility hidden = ChartPresets.ResolveVisibility(
            ChartPresets.IntradayVisible,
            ChartPresets.IntradayVisible,
            ChartPresets.IntradayVisible,
            checks,
            followShown: true,
            presetChanged: false,
            ChartPreset.Intraday,
            shown: null);

        Assert.False(hidden.FollowShown);
        Assert.Equal("Minuette, Minute", hidden.Text);

        DegreeVisibility later = ChartPresets.ResolveVisibility(
            hidden.Text,
            hidden.Text,
            hidden.Text,
            Checks(hidden.Text),
            hidden.FollowShown,
            presetChanged: false,
            ChartPreset.Intraday,
            Count("Subminuette"));

        Assert.False(later.FollowShown);
        Assert.DoesNotContain("Subminuette", ChartPresets.Parse(later.Text));
    }

    [Fact]
    public void Preset_change_sets_the_boxes_and_follows_the_count()
    {
        DegreeVisibility resolved = ChartPresets.ResolveVisibility(
            ChartPresets.IntradayVisible,
            ChartPresets.IntradayVisible,
            ChartPresets.Visible(ChartPreset.Swing),
            Checks(ChartPresets.IntradayVisible),
            followShown: false,
            presetChanged: true,
            ChartPreset.Swing,
            Count("Micro"));

        Assert.True(resolved.FollowShown);
        Assert.Equal("Micro, Minuette, Minute, Minor", resolved.Text);
    }

    [Fact]
    public void Hidden_degree_stays_hidden_when_follow_is_off()
    {
        Pattern count = Count("Minute");
        ChartScene hidden = SceneBuilder.Build(
            count,
            new SceneOptions(false, false, false, VisibleDegrees: ChartPresets.Parse("Minuette")));

        Assert.Empty(hidden.Labels);
        Assert.Empty(hidden.Lines);
        Assert.Equal("Minute", count.Degree);
    }

    private static Dictionary<string, bool> IntradayChecks() => Checks(ChartPresets.IntradayVisible);

    private static Dictionary<string, bool> Checks(string text)
    {
        HashSet<string> selected = ChartPresets.Parse(text);
        var checks = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (string degree in Degree.SmallestToLargest)
            checks[degree] = selected.Contains(degree);
        return checks;
    }

    private static Pattern Count(string degree)
    {
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        Swing[] pivots =
        [
            new(0, 0, time, 100, SwingKind.Low, false),
            new(1, 1, time.AddMinutes(30), 120, SwingKind.High, false),
            new(2, 2, time.AddMinutes(60), 110, SwingKind.Low, false),
            new(3, 3, time.AddMinutes(90), 160, SwingKind.High, false),
            new(4, 4, time.AddMinutes(120), 145, SwingKind.Low, false),
            new(5, 5, time.AddMinutes(150), 175, SwingKind.High, false),
        ];
        return new Pattern(
            PatternFamily.Impulse,
            WaveDirection.Bullish,
            degree,
            pivots,
            [],
            PatternPhase.Complete,
            PivotStatus.Confirmed,
            false,
            70,
            70,
            100,
            "fixture",
            [new RuleCheck("fixture", true, true, "fixture")],
            [],
            []);
    }
}
