namespace ElliottWave;

public readonly record struct DegreePaint(int Red, int Green, int Blue, int Alpha, float Width, int LabelSize);

/// <summary>
/// Display style for one degree. Width and label size depend on the degrees painted in the scene.
/// </summary>
public static class DegreeStyle
{
    public static DegreePaint For(string degree, IReadOnlyCollection<string> paintedDegrees, int fontSize, bool context)
    {
        (int red, int green, int blue) = Color(degree);
        int steps = StepsBelowHighest(degree, paintedDegrees);
        float width = Math.Max(1f, 2.5f - (0.5f * steps));
        int size = Math.Clamp(fontSize, 8, 32);
        int floor = size < 10 ? size : 10;
        int label = Math.Max(floor, size - (2 * steps));
        return new DegreePaint(red, green, blue, context ? 110 : 255, width, label);
    }

    public static IReadOnlyList<string> PaintedDegrees(ChartScene scene)
    {
        var degrees = new HashSet<string>(StringComparer.Ordinal);
        foreach (ChartLine line in scene.Lines)
        {
            if (line.Kind == StrokeKind.Impulse && line.Degree.Length > 0)
                degrees.Add(line.Degree);
        }

        foreach (ChartLabel label in scene.Labels)
        {
            if (label.Degree.Length > 0)
                degrees.Add(label.Degree);
        }

        return degrees.ToArray();
    }

    private static int StepsBelowHighest(string degree, IReadOnlyCollection<string> paintedDegrees)
    {
        int rank = Rank(degree);
        int highest = paintedDegrees.Select(Rank).DefaultIfEmpty(rank).Max();
        if (rank < 0 || highest < 0)
            return 0;

        string[] ordered = paintedDegrees
            .Where(item => Rank(item) >= 0)
            .Distinct(StringComparer.Ordinal)
            .OrderByDescending(Rank)
            .ToArray();
        int index = Array.FindIndex(ordered, item => item == degree);
        return index < 0 ? 0 : index;
    }

    private static int Rank(string degree) => Array.IndexOf(Degree.SmallestToLargest, degree);

    private static (int Red, int Green, int Blue) Color(string degree) => degree switch
    {
        "Submicro" => (120, 120, 120),
        "Micro" => (150, 150, 150),
        "Subminuette" => (70, 130, 140),
        "Minuette" => (30, 144, 180),
        "Minute" => (40, 90, 200),
        "Minor" => (120, 80, 180),
        "Intermediate" => (200, 120, 40),
        "Primary" => (190, 70, 50),
        "Cycle" => (160, 50, 50),
        "Supercycle" => (130, 45, 40),
        "Grand Supercycle" => (100, 30, 40),
        _ => (30, 144, 180),
    };
}
