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
            string text = string.Create(
                CultureInfo.InvariantCulture,
                $"Wave {i + 1} {child.Family} {child.Phase} {child.NormalizedScore:0.##}");
            rows.Add(new PanelRow(Kind, text, Select(i + 1)));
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
        if (wave < 1 || count.Children.Count < wave)
            return null;
        return count.Children[wave - 1];
    }

    public static int? WaveAtBar(Pattern count, int bar)
    {
        ArgumentNullException.ThrowIfNull(count);
        for (int i = 0; i < count.Children.Count; i++)
        {
            if (count.Children[i].End.BarIndex == bar)
                return i + 1;
        }

        for (int i = 0; i < count.Children.Count; i++)
        {
            Pattern child = count.Children[i];
            if (bar >= child.Origin.BarIndex && bar <= child.End.BarIndex)
                return i + 1;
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
}
