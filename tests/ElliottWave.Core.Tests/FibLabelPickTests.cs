using Xunit;

namespace ElliottWave.Tests;

public class FibLabelPickTests
{
    [Fact]
    public void Overlapping_fib_labels_keep_the_emphasized_ratio()
    {
        bool[] keep = FibLabelPick.Keep(
            [new LabelBox(0, 0, 40, 12), new LabelBox(10, 0, 40, 12)],
            [false, true],
            [1, 4],
            [0, 1]);
        Assert.Equal([false, true], keep);
    }

    [Fact]
    public void Separate_fib_labels_are_both_kept()
    {
        bool[] keep = FibLabelPick.Keep(
            [new LabelBox(0, 0, 40, 12), new LabelBox(50, 0, 40, 12)],
            [false, false],
            [1, 2],
            [0, 1]);
        Assert.Equal([true, true], keep);
    }

    [Fact]
    public void Three_overlapping_fib_labels_keep_one()
    {
        bool[] nearer = FibLabelPick.Keep(
            [new LabelBox(0, 0, 40, 12), new LabelBox(8, 0, 40, 12), new LabelBox(16, 0, 40, 12)],
            [false, false, false],
            [5, 1, 3],
            [0, 1, 2]);
        Assert.Equal([false, true, false], nearer);

        bool[] earlier = FibLabelPick.Keep(
            [new LabelBox(0, 0, 40, 12), new LabelBox(8, 0, 40, 12), new LabelBox(16, 0, 40, 12)],
            [false, false, false],
            [2, 2, 4],
            [1, 0, 2]);
        Assert.Equal([false, true, false], earlier);
    }
}
