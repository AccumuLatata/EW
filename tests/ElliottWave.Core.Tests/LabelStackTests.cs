using Xunit;

namespace ElliottWave.Tests;

public class LabelStackTests
{
    [Fact]
    public void Nested_labels_at_one_pivot_have_different_stacks()
    {
        double[] nested =
        [
            100, 130, 110, 170, 140, 190,
            170, 180, 150,
            180, 160, 250, 200, 300,
            270, 285, 240,
            280, 250, 360, 310, 400,
        ];
        Bar[] bars = nested.Select((price, index) =>
        {
            DateTime time = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc).AddMinutes(index);
            return new Bar(index, time, price, price, price, price, 1);
        }).ToArray();
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, 3, Degree.Minute));
        Assert.NotNull(counts.Primary);

        var degrees = new HashSet<string>(StringComparer.Ordinal);
        CollectDegrees(counts.Primary, degrees);
        ChartScene scene = SceneBuilder.Build(
            counts.Primary,
            new SceneOptions(false, false, false, VisibleDegrees: degrees));

        Assert.NotEmpty(scene.Labels);
        foreach (IGrouping<(DateTime Time, double Price), ChartLabel> group in scene.Labels.GroupBy(label => (label.Time, label.Price)))
        {
            ChartLabel[] atPivot = group.ToArray();
            Assert.Equal(atPivot.Length, atPivot.Select(label => label.Stack).Distinct().Count());
            ChartLabel top = atPivot.OrderByDescending(label => DegreeRank(label.Degree)).First();
            Assert.Equal(0, top.Stack);
        }

        Assert.Contains(
            scene.Labels.GroupBy(label => (label.Time, label.Price)),
            group => group.Select(label => label.Degree).Distinct().Count() > 1);
    }

    private static void CollectDegrees(Pattern pattern, HashSet<string> degrees)
    {
        degrees.Add(pattern.Degree);
        foreach (Pattern child in pattern.Children)
            CollectDegrees(child, degrees);
    }

    private static int DegreeRank(string degree)
    {
        int index = Array.IndexOf(Degree.SmallestToLargest, degree);
        return index < 0 ? -1 : index;
    }
}
