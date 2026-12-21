using Xunit;

namespace ElliottWave.Tests;

public class LabelLayoutTests
{
    [Fact]
    public void Label_stack_zero_is_nearest_the_pivot()
    {
        (LabelBox text0, LabelBox plate0) = LabelLayout.Place(100, 200, above: true, 40, 14, previousEdge: 200);
        (LabelBox text1, LabelBox plate1) = LabelLayout.Place(100, 200, above: true, 36, 12, LabelLayout.OuterEdge(plate0, above: true));

        Assert.True(Math.Abs(plate0.Bottom - 200) < Math.Abs(plate1.Bottom - 200));
        Assert.Equal(100, plate0.CenterX, 3);
        Assert.Equal(100, plate1.CenterX, 3);
        Assert.Equal(100, text0.CenterX, 3);
        Assert.Equal(100, text1.CenterX, 3);
        Assert.True(plate0.Bottom <= 192.01f);
        Assert.True(plate1.Bottom <= plate0.Y - 1.99f);
    }

    [Fact]
    public void Low_pivot_labels_sit_below_the_price()
    {
        (LabelBox _, LabelBox plate0) = LabelLayout.Place(80, 150, above: false, 40, 14, previousEdge: 150);
        (LabelBox _, LabelBox plate1) = LabelLayout.Place(80, 150, above: false, 36, 12, LabelLayout.OuterEdge(plate0, above: false));

        Assert.True(plate0.Y >= 157.99f);
        Assert.True(plate1.Y >= plate0.Bottom + 1.99f);
        Assert.True(Math.Abs(plate0.Y - 150) < Math.Abs(plate1.Y - 150));
        Assert.Equal(80, plate0.CenterX, 3);
        Assert.Equal(80, plate1.CenterX, 3);
    }
}
