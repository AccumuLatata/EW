using System.Globalization;

namespace ElliottWave;

public readonly record struct PointerMark(string Name, DateTime TimeUtc, double Price);

/// <summary>
/// Chart marks for pointer actions that have already been placed.
/// Forced marks come from the run swings. A pin mark needs the indicator pin and the resolved sentence.
/// </summary>
public static class PointerMarks
{
    public static IReadOnlyList<PointerMark> Build(
        string? pinnedOriginUtc,
        string? notice,
        IReadOnlyList<Swing> runSwings,
        IReadOnlyList<PointerMark> analystMarks,
        bool deepen,
        DateTime? deepenOriginUtc,
        double? deepenOriginPrice,
        DateTime? deepenEndUtc,
        double? deepenEndPrice,
        DateTime? selectedHeldPivotUtc,
        double? selectedHeldPivotPrice)
    {
        ArgumentNullException.ThrowIfNull(runSwings);
        ArgumentNullException.ThrowIfNull(analystMarks);

        var marks = new List<PointerMark>();
        if (!string.IsNullOrEmpty(pinnedOriginUtc) && TryPinnedTime(notice, out DateTime pinnedAt))
        {
            Swing? swing = Find(runSwings, pinnedAt);
            if (swing is Swing resolved)
                marks.Add(new PointerMark("Pin", resolved.TimeUtc, resolved.Price));
        }

        foreach (Swing swing in runSwings)
        {
            if (swing.Forced)
                marks.Add(new PointerMark("Forced", swing.TimeUtc, swing.Price));
        }

        foreach (PointerMark mark in analystMarks)
            marks.Add(mark with { Name = "Analyst" });

        if (deepen && deepenOriginUtc is DateTime origin && deepenOriginPrice is double originPrice)
            marks.Add(new PointerMark("Deepen", origin, originPrice));
        if (deepen && deepenEndUtc is DateTime end && deepenEndPrice is double endPrice)
            marks.Add(new PointerMark("Deepen", end, endPrice));

        if (selectedHeldPivotUtc is DateTime selected && selectedHeldPivotPrice is double selectedPrice)
            marks.Add(new PointerMark("Move", selected, selectedPrice));

        return marks;
    }

    public static bool TryPinnedTime(string? notice, out DateTime time)
    {
        time = default;
        if (string.IsNullOrEmpty(notice))
            return false;

        const string prefix = "Origin pinned at ";
        int start = notice.IndexOf(prefix, StringComparison.Ordinal);
        if (start < 0)
            return false;

        int from = start + prefix.Length;
        int end = from;
        while (end < notice.Length && notice[end] != ' ' && notice[end] != '\n')
            end++;
        string text = notice[from..end];
        if (text.EndsWith('.'))
            text = text[..^1];
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time);
    }

    private static Swing? Find(IReadOnlyList<Swing> swings, DateTime time)
    {
        foreach (Swing swing in swings)
        {
            if (swing.TimeUtc == time)
                return swing;
        }

        return null;
    }
}
