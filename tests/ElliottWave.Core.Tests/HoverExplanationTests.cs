using Xunit;

namespace ElliottWave.Tests;

public class HoverExplanationTests
{
    [Fact]
    public void Hover_explanation_names_the_stored_ratio()
    {
        string text = HoverExplanation.Text(
            HoverExplanationKind.Wave,
            "((ii))",
            "Wave 2 of wave 1",
            0.4,
            0.382,
            "",
            "",
            "");

        Assert.Contains("Wave 2 of wave 1", text, StringComparison.Ordinal);
        Assert.Contains("0.4", text, StringComparison.Ordinal);
        Assert.Contains("0.382", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Hover_developing_explanation_uses_the_narrative()
    {
        const string invalidation = "Invalidation 262.5: B-D boundary.";
        const string next = "Next: the pattern is complete, and the next structure is a bearish motive wave in the direction of the larger trend.";
        string text = HoverExplanation.Text(
            HoverExplanationKind.DevelopingEnd,
            "((iii))",
            "Wave 3 extension of wave 1",
            0.7,
            0.618,
            "",
            invalidation,
            next);

        Assert.Contains(invalidation, text, StringComparison.Ordinal);
        Assert.Contains(next, text, StringComparison.Ordinal);
    }
}
