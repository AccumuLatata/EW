using System.Globalization;
using System.Text;

namespace ElliottWave;

/// <summary>One saved count. An unheld scenario stays at its saved pivots until invalidation is touched.</summary>
public sealed record Scenario(
    string Id,
    HeldCount Count,
    double InvalidationPrice,
    bool Held,
    bool Invalidated);

/// <summary>Saved scenarios for one chart. At most one scenario is held.</summary>
public static class ScenarioBook
{
    public const int ScenarioCap = 6;

    public static string IdOf(HeldCount count) => count.Id;

    public static string Format(IReadOnlyList<Scenario> scenarios)
    {
        var text = new StringBuilder();
        foreach (Scenario scenario in scenarios)
        {
            if (text.Length > 0)
                text.Append("\n---\n");
            text.Append(scenario.Id).Append('\t')
                .Append(scenario.Held ? "1" : "0").Append('\t')
                .Append(scenario.Invalidated ? "1" : "0").Append('\t')
                .Append(scenario.InvalidationPrice.ToString(CultureInfo.InvariantCulture)).Append('\n')
                .Append(scenario.Count.ToText());
        }

        return text.ToString();
    }

    public static IReadOnlyList<Scenario> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];
        var scenarios = new List<Scenario>();
        foreach (string block in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split("\n---\n", StringSplitOptions.RemoveEmptyEntries))
        {
            int split = block.IndexOf('\n');
            if (split < 0)
                continue;
            string[] head = block[..split].Split('\t');
            if (head.Length != 4
                || !double.TryParse(head[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double invalidation)
                || !HeldCount.TryParse(block[(split + 1)..], out HeldCount? count)
                || count is null)
                continue;
            scenarios.Add(new Scenario(head[0], count, invalidation, head[1] == "1", head[2] == "1"));
            if (scenarios.Count == ScenarioCap)
                break;
        }

        bool heldSeen = false;
        for (int i = 0; i < scenarios.Count; i++)
        {
            if (!scenarios[i].Held)
                continue;
            if (heldSeen)
                scenarios[i] = scenarios[i] with { Held = false };
            heldSeen = true;
        }

        return scenarios;
    }

    public static string Label(Scenario scenario)
    {
        HeldPivot origin = scenario.Count.Tree.Pivots[0];
        HeldPivot end = scenario.Count.Tree.Pivots[^1];
        string state = scenario.Invalidated ? "invalidated" : scenario.Held ? "held" : "saved";
        return $"{scenario.Id} {scenario.Count.Degree} {scenario.Count.Family} {origin.TimeUtc.ToString("o", CultureInfo.InvariantCulture)} {scenario.Count.Phase} end {end.TimeUtc.ToString("o", CultureInfo.InvariantCulture)} {end.Price.ToString("G17", CultureInfo.InvariantCulture)} {state}";
    }
}
