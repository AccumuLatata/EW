using Xunit;

namespace ElliottWave.Tests;

public class DegreeStyleTests
{
    [Fact]
    public void Degree_style_separates_painted_degrees()
    {
        string[] painted = ["Minute", "Minuette", "Subminuette"];
        DegreePaint minute = DegreeStyle.For("Minute", painted, 14, context: false);
        DegreePaint minuette = DegreeStyle.For("Minuette", painted, 14, context: false);
        DegreePaint subminuette = DegreeStyle.For("Subminuette", painted, 14, context: false);

        Assert.NotEqual((minute.Red, minute.Green, minute.Blue), (minuette.Red, minuette.Green, minuette.Blue));
        Assert.NotEqual((minuette.Red, minuette.Green, minuette.Blue), (subminuette.Red, subminuette.Green, subminuette.Blue));
        Assert.NotEqual((minute.Red, minute.Green, minute.Blue), (subminuette.Red, subminuette.Green, subminuette.Blue));
        Assert.Equal(2.5f, minute.Width);
        Assert.Equal(2.0f, minuette.Width);
        Assert.Equal(1.5f, subminuette.Width);
        Assert.Equal(14, minute.LabelSize);
        Assert.Equal(12, minuette.LabelSize);
        Assert.Equal(10, subminuette.LabelSize);
    }

    [Fact]
    public void Context_style_keeps_the_degree_and_lowers_alpha()
    {
        string[] painted = ["Minute"];
        DegreePaint current = DegreeStyle.For("Minute", painted, 14, context: false);
        DegreePaint context = DegreeStyle.For("Minute", painted, 14, context: true);
        Assert.Equal(current.Red, context.Red);
        Assert.Equal(current.Green, context.Green);
        Assert.Equal(current.Blue, context.Blue);
        Assert.Equal(current.Width, context.Width);
        Assert.Equal(110, context.Alpha);
        Assert.Equal(255, current.Alpha);
    }

    [Fact]
    public void Font_size_eight_does_not_shrink_below_eight()
    {
        string[] painted = ["Minute", "Minuette", "Subminuette"];
        Assert.Equal(8, DegreeStyle.For("Minute", painted, 8, context: false).LabelSize);
        Assert.Equal(8, DegreeStyle.For("Minuette", painted, 8, context: false).LabelSize);
        Assert.Equal(8, DegreeStyle.For("Subminuette", painted, 8, context: false).LabelSize);
    }
}
