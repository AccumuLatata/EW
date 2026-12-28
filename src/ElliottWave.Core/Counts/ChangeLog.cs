using System.Globalization;
using System.Text;

namespace ElliottWave;

/// <summary>One hold event in market time.</summary>
public sealed record ChangeEvent(DateTime BarTimeUtc, string Action, string ScenarioId, string Detail);

/// <summary>Latest hold events stored with the chart.</summary>
public static class ChangeLog
{
    public const int ChangeLogCap = 20;

    public const string Hold = "Hold";
    public const string Release = "Release";
    public const string Invalidated = "Invalidated";
    public const string PhaseChanged = "Phase changed";
    public const string Completed = "Completed";
    public const string NeedsReview = "Needs review";
    public const string Corrected = "Corrected";
    public const string FrameOutside = "Frame marked outside";

    public static IReadOnlyList<ChangeEvent> Append(IReadOnlyList<ChangeEvent> events, ChangeEvent next)
    {
        var list = events.ToList();
        list.Add(next);
        if (list.Count > ChangeLogCap)
            list.RemoveRange(0, list.Count - ChangeLogCap);
        return list;
    }

    public static string Format(IReadOnlyList<ChangeEvent> events)
    {
        var text = new StringBuilder();
        foreach (ChangeEvent item in events)
        {
            if (text.Length > 0)
                text.Append('\n');
            text.Append(item.BarTimeUtc.ToString("o", CultureInfo.InvariantCulture)).Append('\t')
                .Append(item.Action).Append('\t')
                .Append(item.ScenarioId).Append('\t')
                .Append(item.Detail);
        }

        return text.ToString();
    }

    public static IReadOnlyList<ChangeEvent> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];
        var events = new List<ChangeEvent>();
        foreach (string line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Split('\t');
            if (parts.Length != 4
                || !DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time))
                continue;
            events.Add(new ChangeEvent(DateTime.SpecifyKind(time, DateTimeKind.Utc), parts[1], parts[2], parts[3]));
        }

        if (events.Count > ChangeLogCap)
            events.RemoveRange(0, events.Count - ChangeLogCap);
        return events;
    }

    public static string Label(ChangeEvent item)
    {
        string detail = string.IsNullOrEmpty(item.Detail) ? "" : " " + item.Detail;
        string scenario = string.IsNullOrEmpty(item.ScenarioId) ? "" : " " + item.ScenarioId;
        return $"{item.BarTimeUtc.ToString("o", CultureInfo.InvariantCulture)} {item.Action}{scenario}{detail}";
    }
}
