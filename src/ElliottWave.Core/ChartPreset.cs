namespace ElliottWave;

public enum ChartPreset
{
    Intraday,
    Swing,
    All,
    Custom,
}

public static class ChartPresets
{
    public const string IntradayVisible = "Subminuette, Minuette, Minute";
    public const string SwingVisible = "Minuette, Minute, Minor";

    public static string Anchor(ChartPreset preset) => preset switch
    {
        ChartPreset.Swing => "Minor",
        ChartPreset.All => Degree.Minute,
        ChartPreset.Custom => Degree.Minute,
        _ => Degree.Minute,
    };

    public static int Depth(ChartPreset preset) => Degree.DefaultDepth;

    public static string Visible(ChartPreset preset) => preset switch
    {
        ChartPreset.Swing => SwingVisible,
        ChartPreset.All => string.Join(", ", Degree.SmallestToLargest),
        ChartPreset.Custom => IntradayVisible,
        _ => IntradayVisible,
    };

    public static ChartPreset Resolve(ChartPreset preset, string anchor, int depth)
    {
        if (preset == ChartPreset.Custom)
            return ChartPreset.Custom;
        bool matches = Anchor(preset) == anchor && Depth(preset) == depth;
        return matches ? preset : ChartPreset.Custom;
    }

    public static HashSet<string> Parse(string? visible)
    {
        var degrees = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(visible))
            return degrees;
        foreach (string part in visible.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (Array.IndexOf(Degree.SmallestToLargest, part) >= 0)
                degrees.Add(part);
        }

        return degrees;
    }
}
