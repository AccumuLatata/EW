using System.Globalization;

namespace ElliottWave;

/// <summary>
/// Panel wave-tree rows from the stored selected count. It does not rescore.
/// </summary>
public static class WaveTree
{
    public const string Kind = "WaveTree";

    public static IReadOnlyList<PanelRow> Rows(Pattern count)
    {
        ArgumentNullException.ThrowIfNull(count);
        var rows = new List<PanelRow>(count.Children.Count);
        for (int i = 0; i < count.Children.Count; i++)
        {
            Pattern child = count.Children[i];
            int wave = WaveOf(count, child, i);
            string text = string.Create(
                CultureInfo.InvariantCulture,
                $"Wave {wave} {child.Family} {child.Phase} {child.NormalizedScore:0.##}");
            rows.Add(new PanelRow(Kind, text, Select(wave)));
        }

        return rows;
    }

    public static EvidenceSelection Select(int wave) =>
        new(StrokeKind.Impulse, "Wave " + wave.ToString(CultureInfo.InvariantCulture), wave);

    public static int? SelectedWave(EvidenceSelection? selection)
    {
        if (selection is null || selection.Kind != StrokeKind.Impulse || !selection.Name.StartsWith("Wave ", StringComparison.Ordinal))
            return null;
        return int.TryParse(selection.Name.AsSpan(5), NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave) && wave > 0
            ? wave
            : null;
    }

    public static Pattern? Child(Pattern count, int wave)
    {
        if (wave < 1)
            return null;
        for (int i = 0; i < count.Children.Count; i++)
        {
            if (WaveOf(count, count.Children[i], i) == wave)
                return count.Children[i];
        }

        return null;
    }

    public static int? WaveAtBar(Pattern count, int bar)
    {
        ArgumentNullException.ThrowIfNull(count);
        for (int i = 0; i < count.Children.Count; i++)
        {
            if (count.Children[i].End.BarIndex == bar)
                return WaveOf(count, count.Children[i], i);
        }

        for (int i = 0; i < count.Children.Count; i++)
        {
            Pattern child = count.Children[i];
            if (bar >= child.Origin.BarIndex && bar <= child.End.BarIndex)
                return WaveOf(count, child, i);
        }

        for (int i = 1; i < count.Pivots.Count; i++)
        {
            if (count.Pivots[i].BarIndex == bar)
                return i;
        }

        for (int i = 1; i < count.Pivots.Count; i++)
        {
            int start = count.Pivots[i - 1].BarIndex;
            int end = count.Pivots[i].BarIndex;
            if (bar >= start && bar <= end)
                return i;
        }

        return null;
    }

    private static int WaveOf(Pattern count, Pattern child, int index)
    {
        if (count.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
            return index + 1;

        for (int i = 0; i < count.Pivots.Count - 1; i++)
        {
            if (count.Pivots[i].TimeUtc == child.Origin.TimeUtc)
                return i + 1;
        }

        return index + 1;
    }
}
