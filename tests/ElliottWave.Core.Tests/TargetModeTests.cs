using Xunit;

namespace ElliottWave.Tests;

public class TargetModeTests
{
    [Fact]
    public void Legacy_show_targets_boolean_maps_to_selected()
    {
        Assert.True(TargetModes.TryRead(false, out TargetMode off));
        Assert.Equal(TargetMode.Off, off);
        Assert.True(TargetModes.TryRead(true, out TargetMode selected));
        Assert.Equal(TargetMode.Selected, selected);

        Assert.True(TargetModes.TryRead(TargetMode.Clusters, out TargetMode clusters));
        Assert.Equal(TargetMode.Clusters, clusters);
        Assert.True(TargetModes.TryRead(TargetMode.Both, out TargetMode both));
        Assert.Equal(TargetMode.Both, both);
        Assert.True(TargetModes.TryRead("Selected", out TargetMode named));
        Assert.Equal(TargetMode.Selected, named);
        Assert.True(TargetModes.TryRead(1, out TargetMode indexed));
        Assert.Equal(TargetMode.Selected, indexed);
        Assert.False(TargetModes.TryRead("checkbox", out _));

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("RewriteLegacyShowTargets(value)", indicator, StringComparison.Ordinal);
        Assert.Contains("base.Settings = value", indicator, StringComparison.Ordinal);
        int rewrite = indicator.IndexOf("RewriteLegacyShowTargets(value)", StringComparison.Ordinal);
        int apply = indicator.IndexOf("base.Settings = value", StringComparison.Ordinal);
        Assert.True(rewrite >= 0 && apply > rewrite);
        Assert.Contains("ShowChartReading { get; set; } = true", indicator, StringComparison.Ordinal);
        Assert.Contains("TargetMode.Selected", indicator, StringComparison.Ordinal);
    }
}
