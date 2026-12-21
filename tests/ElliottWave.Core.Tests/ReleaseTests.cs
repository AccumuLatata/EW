using Xunit;

namespace ElliottWave.Tests;

public class ReleaseTests
{
    [Fact]
    public void Empty_chart_draws_nothing_and_does_not_throw()
    {
        var cache = new AnalysisCache();
        cache.OnBarClose([], new AnalysisRequest(), "TEST", "1m");
        ChartScene scene = cache.Scene(CountSlot.Primary, SceneOptions.LabelsOnly);
        Assert.Empty(scene.Lines);
        Assert.Empty(scene.Labels);
        Assert.Null(cache.Counts.Primary);
        Assert.False(SessionWindow.LastBarIsForming([], []));
        IReadOnlyList<Bar> selected = SessionWindow.Select(
            [],
            WindowMode.RegularSession,
            new TimeOnly(9, 30),
            new TimeOnly(16, 0),
            "America/New_York",
            out _);
        Assert.Empty(selected);
    }

    [Fact]
    public void Tick_size_sets_the_price_decimals()
    {
        Assert.Equal("0.00", PriceText.Format(0.01));
        Assert.Equal("0.00", PriceText.Format(0.25));
        Assert.Equal("0.0", PriceText.Format(0.5));
        Assert.Equal("0", PriceText.Format(1));
        Assert.Equal("0.000", PriceText.Format(0.001));
        Assert.Equal("0.00", PriceText.Format(0));

        Bar[] bars = [Bar.Point(0, 100.126), Bar.Point(1, 120.126), Bar.Point(2, 110.126), Bar.Point(3, 160.126), Bar.Point(4, 145.126), Bar.Point(5, 175.126)];
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.4, 50, 5, 1));
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, new SceneOptions(false, false, true, PriceFormat: PriceText.Format(0.01)));
        string shown = counts.Primary.InvalidationPrice.ToString(PriceText.Format(0.01), System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains(shown, scene.Reasoning, StringComparison.Ordinal);
        Assert.DoesNotContain("100.126", scene.Reasoning, StringComparison.Ordinal);
        Assert.Matches(@"\d+\.\d{2}", shown);
    }

    [Fact]
    public void Indicator_clips_drawings_to_the_chart_window()
    {
        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("graphics.SetClip(window.ClientRectangle)", indicator, StringComparison.Ordinal);
        Assert.Contains("graphics.SetClip(previousClip)", indicator, StringComparison.Ordinal);
        Assert.Contains("PriceText.Format", indicator, StringComparison.Ordinal);
        Assert.Contains("OnChartMouseDown(object? sender, ChartMouseNativeEventArgs args)", indicator, StringComparison.Ordinal);
        Assert.Contains("[InputParameter(\"Max swing step\", 80, 1, 11, 1, 0)]", indicator, StringComparison.Ordinal);
        Assert.Contains("public int MaxSwingStep { get; set; } = 5;", indicator, StringComparison.Ordinal);

        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string indicatorProject = File.ReadAllText(Path.Combine(root, "src", "ElliottWave.Quantower", "ElliottWave.Quantower.csproj"));
        string panelProject = File.ReadAllText(Path.Combine(root, "src", "ElliottWave.Quantower.Panel", "ElliottWave.Quantower.Panel.csproj"));
        Assert.Contains("SupportedOSPlatformAttribute", indicatorProject, StringComparison.Ordinal);
        Assert.Contains("SupportedOSPlatformAttribute", panelProject, StringComparison.Ordinal);
        Assert.DoesNotContain("TradingPlatform.PresentationLayer.Renderers.dll", panelProject, StringComparison.Ordinal);

        string panel = File.ReadAllText(Path.Combine(root, "src", "ElliottWave.Quantower.Panel", "ElliottWavePanel.cs"));
        Assert.Contains("IList<SettingItem> Settings", panel, StringComparison.Ordinal);
    }
}
