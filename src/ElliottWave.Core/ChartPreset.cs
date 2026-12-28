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

    public static string Format(IEnumerable<string> degrees)
    {
        var selected = new HashSet<string>(degrees, StringComparer.Ordinal);
        return string.Join(", ", Degree.SmallestToLargest.Where(selected.Contains));
    }

    public static string Format(IReadOnlyDictionary<string, bool> checks) =>
        Format(Degree.SmallestToLargest.Where(degree => checks.TryGetValue(degree, out bool on) && on));

    public static IReadOnlyList<string> DegreesOf(Pattern pattern)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Walk(pattern, found, seen);
        return found;
    }

    /// <summary>
    /// Checkbox state for the chart. A saved Visible degrees line still loads.
    /// While Show counted degrees is on, the shown count's degrees turn on.
    /// Turning one of those degrees off switches Show counted degrees off.
    /// </summary>
    public static DegreeVisibility ResolveVisibility(
        string? previousText,
        string? previousChecks,
        string? currentText,
        IReadOnlyDictionary<string, bool> checks,
        bool followShown,
        bool presetChanged,
        ChartPreset preset,
        Pattern? shown)
    {
        HashSet<string> selected;
        if (presetChanged && preset != ChartPreset.Custom)
        {
            selected = Parse(Visible(preset));
            followShown = true;
        }
        else
        {
            string fromChecks = Format(checks);
            bool textEdited = previousText is not null
                && !string.Equals(currentText ?? "", previousText, StringComparison.Ordinal);
            bool checksEdited = previousChecks is not null
                && !string.Equals(fromChecks, previousChecks, StringComparison.Ordinal);
            if (previousText is null)
            {
                string defaults = Format(Parse(IntradayVisible));
                bool checksAreDefault = string.Equals(fromChecks, defaults, StringComparison.Ordinal);
                string saved = Format(Parse(currentText));
                if (!checksAreDefault)
                {
                    selected = Parse(fromChecks);
                    followShown = false;
                }
                else if (!string.Equals(saved, defaults, StringComparison.Ordinal))
                {
                    selected = Parse(currentText);
                    followShown = false;
                }
                else
                    selected = Parse(fromChecks);
            }
            else if (textEdited && !checksEdited)
            {
                selected = Parse(currentText);
                followShown = false;
            }
            else if (checksEdited)
            {
                selected = Parse(fromChecks);
                followShown = false;
            }
            else
                selected = Parse(fromChecks);
        }

        if (followShown && shown is not null)
        {
            foreach (string degree in DegreesOf(shown))
                selected.Add(degree);
        }

        return new DegreeVisibility(Format(selected), followShown);
    }

    private static void Walk(Pattern pattern, List<string> found, HashSet<string> seen)
    {
        if (Array.IndexOf(Degree.SmallestToLargest, pattern.Degree) >= 0 && seen.Add(pattern.Degree))
            found.Add(pattern.Degree);
        foreach (Pattern child in pattern.Children)
            Walk(child, found, seen);
    }
}

public sealed record DegreeVisibility(string Text, bool FollowShown);
