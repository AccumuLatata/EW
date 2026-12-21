using System.Globalization;

namespace ElliottWave;

public enum HoverExplanationKind
{
    Miss,
    Wave,
    Channel,
    Context,
    DevelopingEnd,
}

/// <summary>
/// Formats the hover explanation from stored names, ratios, and narrative sentences.
/// It does not score, call Analyze, or invent a ratio.
/// </summary>
public static class HoverExplanation
{
    public const string ContextSentence = "This is the completed wave before the current count.";

    public static string Text(
        HoverExplanationKind kind,
        string waveLabel,
        string fibName,
        double measuredRatio,
        double idealRatio,
        string channelName,
        string invalidationSentence,
        string nextWaveSentence)
    {
        return kind switch
        {
            HoverExplanationKind.Miss => "",
            HoverExplanationKind.Context => ContextSentence,
            HoverExplanationKind.Channel => channelName,
            HoverExplanationKind.Wave => WaveText(waveLabel, fibName, measuredRatio, idealRatio),
            HoverExplanationKind.DevelopingEnd => DevelopingText(waveLabel, fibName, measuredRatio, idealRatio, invalidationSentence, nextWaveSentence),
            _ => "",
        };
    }

    public static string StoredChannel(Pattern? shown, ChartLine line)
    {
        if (shown is null || line.Kind != StrokeKind.Channel)
            return "";

        string? found = FindChannel(shown, line);
        return found ?? line.Label;
    }

    private static string WaveText(string waveLabel, string fibName, double measuredRatio, double idealRatio)
    {
        if (string.IsNullOrEmpty(fibName))
            return waveLabel;

        return FibSentence(fibName, measuredRatio, idealRatio);
    }

    private static string DevelopingText(
        string waveLabel,
        string fibName,
        double measuredRatio,
        double idealRatio,
        string invalidationSentence,
        string nextWaveSentence)
    {
        string lead = WaveText(waveLabel, fibName, measuredRatio, idealRatio);
        if (string.IsNullOrEmpty(lead))
            return Join(invalidationSentence, nextWaveSentence);
        return Join(lead, invalidationSentence, nextWaveSentence);
    }

    private static string FibSentence(string fibName, double measuredRatio, double idealRatio) =>
        $"{fibName} measured {measuredRatio.ToString("0.###", CultureInfo.InvariantCulture)}, ideal {idealRatio.ToString("0.###", CultureInfo.InvariantCulture)}.";

    private static string Join(params string[] parts) =>
        string.Join("\n", parts.Where(part => !string.IsNullOrEmpty(part)));

    private static string? FindChannel(Pattern pattern, ChartLine line)
    {
        foreach (ChannelEvidence channel in pattern.Channels)
        {
            if (SameLine(channel.Base, line) || SameLine(channel.Parallel, line))
                return channel.Name;
        }

        foreach (Pattern child in pattern.Children)
        {
            string? found = FindChannel(child, line);
            if (found is not null)
                return found;
        }

        return null;
    }

    private static bool SameLine(ChannelLine channel, ChartLine line) =>
        channel.Name == line.Label
        && channel.Time1 == line.Time1
        && channel.Time2 == line.Time2
        && channel.Price1 == line.Price1
        && channel.Price2 == line.Price2;
}
