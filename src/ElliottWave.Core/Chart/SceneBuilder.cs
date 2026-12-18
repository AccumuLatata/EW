using System.Globalization;
using System.Text;

namespace ElliottWave;

public sealed record SceneOptions(bool ShowFibs, bool ShowChannels, bool ShowReasoning)
{
    public static SceneOptions LabelsOnly { get; } = new(false, false, false);
}

public static class SceneBuilder
{
    public static ChartScene Build(ImpulseCount? count, SceneOptions options, string? emptyReason = null)
    {
        if (count is null)
        {
            return new ChartScene([], [], options.ShowReasoning ? emptyReason ?? "No valid impulse in this window." : null);
        }

        var lines = new List<ChartLine>();
        var labels = new List<ChartLabel>();
        bool bull = count.Direction == WaveDirection.Bullish;

        for (int i = 0; i < 5; i++)
        {
            Swing from = count.Pivots[i];
            Swing to = count.Pivots[i + 1];
            lines.Add(new ChartLine(
                StrokeKind.Impulse,
                from.TimeUtc,
                from.Price,
                to.TimeUtc,
                to.Price,
                (i + 1).ToString(CultureInfo.InvariantCulture)));
        }

        for (int i = 1; i <= 5; i++)
        {
            Swing pivot = count.Pivots[i];
            bool above = bull ? i % 2 == 1 : i % 2 == 0;
            string text = i == 5 && count.Truncated ? "(5) truncated" : $"({i})";
            labels.Add(new ChartLabel(pivot.TimeUtc, pivot.Price, text, above));
        }

        lines.Add(new ChartLine(
            StrokeKind.Invalidation,
            count.Origin.TimeUtc,
            count.InvalidationPrice,
            count.End.TimeUtc,
            count.InvalidationPrice,
            "invalidation"));

        if (options.ShowFibs)
        {
            foreach (IGrouping<string, FibEvidence> group in count.Fibs.GroupBy(fib => fib.Name))
            {
                FibEvidence nearest = group.MinBy(fib => fib.Deviation)!;
                foreach (FibEvidence fib in group.Where(fib => fib.Deviation <= 0.12 || ReferenceEquals(fib, nearest)))
                {
                    lines.Add(new ChartLine(
                        StrokeKind.Fibonacci,
                        fib.FromTime,
                        fib.LevelPrice,
                        fib.ToTime,
                        fib.LevelPrice,
                        $"{fib.Name} {fib.ExpectedRatio.ToString("0.###", CultureInfo.InvariantCulture)}"));
                }
            }
        }

        if (options.ShowChannels)
        {
            foreach (ChannelEvidence channel in count.Channels)
            {
                lines.Add(ToChart(channel.Base));
                lines.Add(ToChart(channel.Parallel));
            }
        }

        string? reasoning = options.ShowReasoning ? Describe(count) : null;
        return new ChartScene(lines, labels, reasoning);
    }

    private static ChartLine ToChart(ChannelLine line) =>
        new(StrokeKind.Channel, line.Time1, line.Price1, line.Time2, line.Price2, line.Name);

    public static string Describe(ImpulseCount count)
    {
        var text = new StringBuilder();
        string side = count.Direction == WaveDirection.Bullish ? "Bullish" : "Bearish";
        string developing = count.LastPivotDeveloping ? ", last pivot unconfirmed" : "";
        string truncated = count.Truncated ? ", fifth truncated" : "";
        text.Append(CultureInfo.InvariantCulture, $"{side} impulse, guideline score {count.Score:0.##}{truncated}{developing}");

        foreach (RuleCheck rule in count.Rules.Where(rule => rule.Required || !rule.Passed))
            text.Append('\n').Append(rule.Detail);

        text.Append('\n').Append(CultureInfo.InvariantCulture, $"Invalidation {Format(count.InvalidationPrice)}: {count.InvalidationRule}");
        return text.ToString();
    }

    private static string Format(double price) => price.ToString("0.########", CultureInfo.InvariantCulture);
}
