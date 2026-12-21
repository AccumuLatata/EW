using Xunit;

namespace ElliottWave.Tests;

public class HoverHitTests
{
    [Fact]
    public void Hover_prefers_the_label_over_the_line()
    {
        HoverLabel[] labels = [new(10, 10, 20, 12, "Minute", false, 0, 4)];
        HoverLine[] lines = [new(0, 16, 40, 16, "Minute", false, 4)];
        HoverHit? hit = HoverHitTest.Find(20, 16, labels, lines);
        Assert.NotNull(hit);
        Assert.True(hit.Value.Label);
        Assert.Equal(0, hit.Value.Index);
    }

    [Fact]
    public void Hover_miss_returns_none()
    {
        HoverLabel[] labels = [new(10, 10, 20, 12, "Minute", false, 0, 4)];
        HoverLine[] lines = [new(0, 16, 40, 16, "Minute", false, 4)];
        Assert.Null(HoverHitTest.Find(80, 80, labels, lines));
    }

    [Fact]
    public void Hover_prefers_the_shown_count_over_context()
    {
        HoverLine[] lines =
        [
            new(0, 10, 40, 10, "Minute", true, 3),
            new(0, 10, 40, 10, "Minute", false, 3),
        ];
        HoverHit? hit = HoverHitTest.Find(20, 10, [], lines);
        Assert.NotNull(hit);
        Assert.False(hit.Value.Label);
        Assert.False(hit.Value.Context);
        Assert.Equal(1, hit.Value.Index);
    }

    [Fact]
    public void Hover_prefers_the_higher_degree_label()
    {
        HoverLabel[] labels =
        [
            new(10, 10, 20, 12, "Subminuette", false, 1, 5),
            new(10, 10, 20, 12, "Minuette", false, 0, 5),
        ];
        HoverHit? hit = HoverHitTest.Find(20, 16, labels, []);
        Assert.NotNull(hit);
        Assert.True(hit.Value.Label);
        Assert.Equal("Minuette", hit.Value.Degree);
        Assert.Equal(1, hit.Value.Index);
    }
}
