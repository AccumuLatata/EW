using System.Globalization;
using System.Text;

namespace ElliottWave;

public sealed record SceneOptions(
    bool ShowFibs,
    bool ShowChannels,
    bool ShowReasoning,
    bool ShowInvalidation = true,
    bool ShowTargets = false,
    IReadOnlySet<string>? VisibleDegrees = null,
    string PriceFormat = "0.########",
    bool ShowContext = false,
    ChannelDegree ChannelDegree = ChannelDegree.AllVisible,
    TargetMode Targets = TargetMode.Off)
{
    public static SceneOptions LabelsOnly { get; } = new(false, false, false);

    public TargetMode TargetDisplay =>
        Targets != TargetMode.Off ? Targets : ShowTargets ? TargetMode.Selected : TargetMode.Off;

    public bool ShowsSelectedTargets => TargetDisplay is TargetMode.Selected or TargetMode.Both;

    public bool ShowsClusters => TargetDisplay is TargetMode.Clusters or TargetMode.Both;
}

public enum ChannelDegree
{
    Top,
    AllVisible,
}

public static class SceneBuilder
{
    public static IReadOnlyList<ChartLine> Targets(Pattern count, double latestAtr = double.NaN, IReadOnlyList<Bar>? bars = null)
    {
        var lines = new List<ChartLine>();
        AddTargets(count, lines, double.IsFinite(count.VisitAtr) ? count.VisitAtr : latestAtr, bars: bars);
        return lines;
    }

    public static ChartScene Build(Pattern? count, SceneOptions options, string? emptyReason = null, string? notice = null, EvidenceSelection? emphasis = null, Pattern? context = null, double latestAtr = double.NaN, CountSet? counts = null, CountSlot slot = CountSlot.Primary, IReadOnlyList<Bar>? bars = null, double tickSize = 0.01, string? latticeId = null)
    {
        if (count is null)
        {
            return new ChartScene([], [], Reasoning(options, emptyReason ?? "No valid count in this window.", notice));
        }

        var lines = new List<ChartLine>();
        var labels = new List<ChartLabel>();
        if (options.ShowContext)
        {
            IReadOnlyList<Pattern> chain = counts?.ContextChain is { Count: > 0 } stored
                ? stored
                : context is null ? [] : [context];
            foreach (Pattern prior in chain)
                AddPattern(prior, options, lines, labels, emphasis: null, evidence: false, channels: false, latestAtr, context: true, shownRoot: false);
        }
        AddPattern(count, options, lines, labels, emphasis, evidence: true, channels: true, latestAtr, context: false, shownRoot: true, bars);
        if (options.ShowsClusters && counts is not null)
            lines.AddRange(ConsensusClusters.Lines(ConsensusClusters.Build(counts, latestAtr, tickSize, bars)));
        StackLabels(labels);
        string text = Describe(count, options.PriceFormat);
        if (counts is not null)
        {
            foreach (string sentence in CountNarrative.SentencesFor(counts, slot, latticeId, options.PriceFormat))
                text += "\n" + sentence;
        }

        return new ChartScene(lines, labels, Reasoning(options, text, notice));
    }

    private static void AddPattern(
        Pattern count,
        SceneOptions options,
        List<ChartLine> lines,
        List<ChartLabel> labels,
        EvidenceSelection? emphasis,
        bool evidence,
        bool channels,
        double latestAtr,
        bool context,
        bool shownRoot,
        IReadOnlyList<Bar>? bars = null)
    {
        if (DegreeVisible(options, count.Degree))
        {
            for (int i = 0; i < count.Pivots.Count - 1; i++)
            {
                Swing from = count.Pivots[i];
                Swing to = count.Pivots[i + 1];
                lines.Add(new ChartLine(
                    StrokeKind.Impulse,
                    from.TimeUtc,
                    from.Price,
                    to.TimeUtc,
                    to.Price,
                    count.Family == PatternFamily.Impulse
                        ? (i + 1).ToString(CultureInfo.InvariantCulture)
                        : "",
                    shownRoot && Emphasized(emphasis, StrokeKind.Impulse, "Wave " + (i + 1).ToString(CultureInfo.InvariantCulture), i + 1),
                    Bar1: from.BarIndex,
                    Bar2: to.BarIndex,
                    Degree: count.Degree,
                    Context: context));
            }

            foreach ((int index, string text) in Marks(count))
            {
                if (index < 0 || index >= count.Pivots.Count)
                    continue;

                Swing pivot = count.Pivots[index];
                labels.Add(new ChartLabel(pivot.TimeUtc, pivot.Price, text, pivot.Kind == SwingKind.High, pivot.IsDeveloping, count.Degree, BarIndex: pivot.BarIndex, Context: context));
            }

            if ((count.End.IsDeveloping || count.Status == PivotStatus.Developing) && labels.TrueForAll(label => !label.Hollow || label.Degree != count.Degree))
            {
                labels.Add(new ChartLabel(
                    count.End.TimeUtc,
                    count.End.Price,
                    DevelopingGlyph(count),
                    count.End.Kind == SwingKind.High,
                    true,
                    count.Degree,
                    BarIndex: count.End.BarIndex,
                    Context: context));
            }
        }

        if (evidence && DegreeVisible(options, count.Degree))
        {
            if (options.ShowInvalidation
                && double.IsFinite(count.InvalidationPrice)
                && !string.IsNullOrEmpty(count.InvalidationRule))
            {
                lines.Add(new ChartLine(
                    StrokeKind.Invalidation,
                    count.Origin.TimeUtc,
                    count.InvalidationPrice,
                    count.End.TimeUtc,
                    count.InvalidationPrice,
                    "invalidation",
                    Degree: count.Degree,
                    Context: context));
            }

            if (options.ShowsSelectedTargets && !context)
                AddTargets(count, lines, double.IsFinite(count.VisitAtr) ? count.VisitAtr : latestAtr, context, bars);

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
                            $"{fib.Name} {fib.ExpectedRatio.ToString("0.###", CultureInfo.InvariantCulture)}",
                            Emphasized(emphasis, StrokeKind.Fibonacci, fib.Name, fib.ExpectedRatio),
                            Degree: count.Degree,
                            Context: context));
                    }
                }
            }

        }

        bool topOnly = options.ChannelDegree == ElliottWave.ChannelDegree.Top;
        if (channels && options.ShowChannels && DegreeVisible(options, count.Degree) && (!topOnly || shownRoot))
        {
            foreach (ChannelEvidence channel in count.Channels)
            {
                if (topOnly && count.Children.Any(child => child.Channels.Any(owned => Owns(owned, channel))))
                    continue;

                string degree = ChannelDegree(count, channel);
                AddChannel(lines, ToChart(channel.Base, emphasis, channel.Name, degree, context));
                AddChannel(lines, ToChart(channel.Parallel, emphasis, channel.Name, degree, context));
            }
        }

        foreach (Pattern child in count.Children)
            AddPattern(child, options, lines, labels, emphasis, evidence: false, channels, latestAtr, context, shownRoot: false);
    }

    private static void StackLabels(List<ChartLabel> labels)
    {
        foreach (IGrouping<(DateTime Time, double Price), (ChartLabel Label, int Index)> group in labels
            .Select((label, index) => (Label: label, Index: index))
            .GroupBy(item => (item.Label.Time, item.Label.Price)))
        {
            int stack = 0;
            foreach ((ChartLabel label, int index) in group
                .OrderByDescending(item => DegreeRank(item.Label.Degree))
                .ThenBy(item => item.Index))
            {
                labels[index] = label with { Stack = stack };
                stack++;
            }
        }
    }

    private static int DegreeRank(string degree)
    {
        int index = Array.IndexOf(Degree.SmallestToLargest, degree);
        return index < 0 ? -1 : index;
    }

    private static string? Reasoning(SceneOptions options, string? text, string? notice)
    {
        if (!options.ShowReasoning)
            return null;

        if (string.IsNullOrEmpty(notice))
            return text;

        return string.IsNullOrEmpty(text) ? notice : text + "\n" + notice;
    }

    private static void AddChannel(List<ChartLine> lines, ChartLine line)
    {
        if (lines.Exists(existing =>
            existing.Kind == StrokeKind.Channel
            && existing.Label == line.Label
            && existing.Bar1 == line.Bar1
            && existing.Bar2 == line.Bar2
            && existing.Price1 == line.Price1
            && existing.Price2 == line.Price2
            && existing.Time1 == line.Time1
            && existing.Time2 == line.Time2))
        {
            return;
        }

        lines.Add(line);
    }

    private static string ChannelDegree(Pattern count, ChannelEvidence channel)
    {
        foreach (Pattern child in count.Children)
        {
            if (child.Channels.Any(owned => Owns(owned, channel)))
                return child.Degree;
        }

        return count.Degree;
    }

    private static bool Owns(ChannelEvidence owned, ChannelEvidence channel) =>
        owned.Name == channel.Name
        && owned.Base.Bar1 == channel.Base.Bar1
        && owned.Base.Bar2 == channel.Base.Bar2
        && owned.Parallel.Bar1 == channel.Parallel.Bar1
        && owned.Parallel.Bar2 == channel.Parallel.Bar2;

    private static ChartLine ToChart(ChannelLine line, EvidenceSelection? emphasis, string channelName, string degree, bool context) =>
        new(
            StrokeKind.Channel,
            line.Time1,
            line.Price1,
            line.Time2,
            line.Price2,
            line.Name,
            Emphasized(emphasis, StrokeKind.Channel, channelName, 0),
            line.Bar1 >= 0 ? line.Bar1 : null,
            line.Bar2 >= 0 ? line.Bar2 : null,
            degree,
            context);

    private static bool Emphasized(EvidenceSelection? emphasis, StrokeKind kind, string name, double ratio) =>
        emphasis is not null
        && emphasis.Kind == kind
        && emphasis.Name == name
        && Math.Abs(emphasis.ExpectedRatio - ratio) <= 1e-9;

    public static string Describe(Pattern count) => Describe(count, "0.########");

    public static string Describe(Pattern count, string priceFormat)
    {
        var text = new StringBuilder();
        string side = count.Direction == WaveDirection.Bullish ? "Bullish" : "Bearish";
        string developing = count.LastPivotDeveloping ? ", last pivot unconfirmed" : "";
        string truncated = count.Truncated ? ", fifth truncated" : "";
        string running = count.Running ? ", running" : "";
        text.Append(CultureInfo.InvariantCulture, $"{side} {FamilyName(count.Family)}{running}, guideline score {count.NormalizedScore:0.##}{truncated}{developing}");

        foreach (RuleCheck rule in count.Rules.Where(rule => rule.Required || !rule.Passed))
            text.Append('\n').Append(rule.Detail);

        if (double.IsFinite(count.InvalidationPrice) && count.InvalidationRule.Length > 0)
            text.Append('\n').Append(CultureInfo.InvariantCulture, $"Invalidation {Format(count.InvalidationPrice, priceFormat)}: {count.InvalidationRule}");

        if (count.LimitPrice is double limit && count.LimitRule.Length > 0)
            text.Append('\n').Append(CultureInfo.InvariantCulture, $"Limit {Format(limit, priceFormat)}: {count.LimitRule}");

        return text.ToString();
    }

    private static void AddTargets(Pattern count, List<ChartLine> lines, double latestAtr, bool context = false, IReadOnlyList<Bar>? bars = null)
    {
        int next = ExpectedSign(count);
        FibEvidence? cluster = count.Fibs.FirstOrDefault(fib =>
            fib.Name == "Fib cluster" && Ahead(fib.LevelPrice, count.End.Price, next));
        if (cluster is not null)
        {
            double low = Math.Min(cluster.FromPrice, cluster.ExpectedRatio);
            double high = Math.Max(cluster.FromPrice, cluster.ExpectedRatio);
            lines.Add(Zone(count, low, high, "Fib cluster", context, bars));
        }

        bool triangleOpen = PatternPositions.IsTriangle(count)
            && (count.Status == PivotStatus.Developing || count.End.IsDeveloping || count.VisitDeveloping || count.Phase != PatternPhase.Complete);
        FibEvidence[] thrust = count.Fibs.Where(fib => fib.Name == "Triangle thrust").ToArray();
        if (!triangleOpen && thrust.Length >= 2)
        {
            double low = thrust.Min(fib => fib.LevelPrice);
            double high = thrust.Max(fib => fib.LevelPrice);
            double center = (low + high) / 2;
            if (Ahead(center, count.End.Price, next))
                lines.Add(Zone(count, low, high, "Triangle thrust", context, bars));
        }

        if (lines.Exists(line => line.Kind == StrokeKind.Target))
            return;

        FibEvidence[] ahead = count.Fibs
            .Where(fib => GuidelinePass.IsPriceLevel(fib.Name) && Ahead(fib.LevelPrice, count.End.Price, next))
            .Where(fib => !double.IsFinite(latestAtr) || Math.Abs(fib.LevelPrice - count.End.Price) <= 4 * latestAtr)
            .OrderBy(fib => Math.Abs(fib.LevelPrice - count.End.Price))
            .ToArray();
        if (ahead.Length == 0)
            return;

        double level = ahead[0].LevelPrice;
        lines.Add(Zone(count, level, level, ahead[0].Name, context, bars));
    }

    private static ChartLine Zone(Pattern count, double low, double high, string label, bool context, IReadOnlyList<Bar>? bars)
    {
        DateTime start = count.End.TimeUtc;
        DateTime end = count.End.TimeUtc;
        if (VisitWindow.TryProject(count, bars, out DateTime windowStart, out DateTime windowEnd, out _))
        {
            start = windowStart;
            end = windowEnd;
            string prices = low == high
                ? low.ToString("0.########", CultureInfo.InvariantCulture)
                : $"{low.ToString("0.########", CultureInfo.InvariantCulture)} to {high.ToString("0.########", CultureInfo.InvariantCulture)}";
            label = $"{label} {prices} {start:yyyy-MM-dd HH:mm} to {end:yyyy-MM-dd HH:mm}";
        }

        return new(StrokeKind.Target, start, low, end, high, label, Degree: count.Degree, Context: context);
    }

    private static bool Ahead(double level, double end, int sign) =>
        (level - end) * sign > PriceMath.Epsilon(end);

    private static int ExpectedSign(Pattern count)
    {
        int sign = count.Direction == WaveDirection.Bullish ? 1 : -1;
        if (count.End.IsDeveloping || count.Status == PivotStatus.Developing || count.VisitDeveloping)
            return count.End.Kind == SwingKind.High ? 1 : -1;
        if (PatternPositions.IsTriangle(count) && count.Phase == PatternPhase.Complete)
            return sign;
        return count.End.Kind == SwingKind.High ? -1 : 1;
    }

    private static string DevelopingGlyph(Pattern count)
    {
        if (count.Family is PatternFamily.DoubleZigzag or PatternFamily.DoubleThree)
            return Degree.Letter(count.Degree, 'Y');
        if (count.Family is PatternFamily.TripleZigzag or PatternFamily.TripleThree)
            return Degree.Letter(count.Degree, count.Pivots.Count > 8 ? 'Z' : 'Y');
        if (count.Family == PatternFamily.Impulse || count.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
            return Degree.MotiveGlyph(count.Degree, Math.Clamp(count.Pivots.Count - 1, 1, 5));
        return Degree.CorrectiveGlyph(count.Degree, Math.Clamp(count.Pivots.Count - 1, 1, 5));
    }

    private static IEnumerable<(int Index, string Text)> Marks(Pattern count)
    {
        if (count.Family == PatternFamily.Impulse)
        {
            for (int i = 1; i <= 5 && i < count.Pivots.Count; i++)
            {
                string glyph = Degree.MotiveGlyph(count.Degree, i);
                yield return (i, i == 5 && count.Truncated ? glyph + " truncated" : glyph);
            }
            yield break;
        }

        if (count.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal)
        {
            for (int i = 1; i <= 5 && i < count.Pivots.Count; i++)
                yield return (i, Degree.MotiveGlyph(count.Degree, i));
            yield break;
        }

        if (count.Family == PatternFamily.DoubleZigzag)
        {
            yield return (3, Degree.Letter(count.Degree, 'W'));
            yield return (4, Degree.Letter(count.Degree, 'X'));
            yield return (7, Degree.Letter(count.Degree, 'Y'));
            yield break;
        }

        if (count.Family == PatternFamily.TripleZigzag)
        {
            yield return (3, Degree.Letter(count.Degree, 'W'));
            yield return (4, Degree.Letter(count.Degree, 'X'));
            yield return (7, Degree.Letter(count.Degree, 'Y'));
            yield return (8, Degree.Letter(count.Degree, 'X'));
            yield return (11, Degree.Letter(count.Degree, 'Z'));
            yield break;
        }

        if (PatternPositions.IsTriangle(count))
        {
            yield return (1, Degree.CorrectiveGlyph(count.Degree, 1));
            yield return (2, Degree.CorrectiveGlyph(count.Degree, 2));
            yield return (3, Degree.CorrectiveGlyph(count.Degree, 3));
            yield return (4, Degree.CorrectiveGlyph(count.Degree, 4));
            yield return (5, Degree.CorrectiveGlyph(count.Degree, 5));
            yield break;
        }

        if (count.Family == PatternFamily.DoubleThree && count.Children.Count == 2)
        {
            int w = count.Children[0].Pivots.Count;
            yield return (w - 1, Degree.Letter(count.Degree, 'W'));
            yield return (w, Degree.Letter(count.Degree, 'X'));
            yield return (w + count.Children[1].Pivots.Count - 1, Degree.Letter(count.Degree, 'Y'));
            yield break;
        }

        if (count.Family == PatternFamily.TripleThree && count.Children.Count == 3)
        {
            int w = count.Children[0].Pivots.Count;
            int y = count.Children[1].Pivots.Count;
            yield return (w - 1, Degree.Letter(count.Degree, 'W'));
            yield return (w, Degree.Letter(count.Degree, 'X'));
            yield return (w + y - 1, Degree.Letter(count.Degree, 'Y'));
            yield return (w + y, Degree.Letter(count.Degree, 'X'));
            yield return (w + y + count.Children[2].Pivots.Count - 1, Degree.Letter(count.Degree, 'Z'));
            yield break;
        }

        yield return (1, Degree.CorrectiveGlyph(count.Degree, 1));
        yield return (2, Degree.CorrectiveGlyph(count.Degree, 2));
        yield return (3, Degree.CorrectiveGlyph(count.Degree, 3));
    }

    private static string FamilyName(PatternFamily family) => family switch
    {
        PatternFamily.Impulse => "impulse",
        PatternFamily.Zigzag => "zigzag",
        PatternFamily.DoubleZigzag => "double zigzag",
        PatternFamily.TripleZigzag => "triple zigzag",
        PatternFamily.RegularFlat => "regular flat",
        PatternFamily.ExpandedFlat => "expanded flat",
        PatternFamily.RunningFlat => "running flat",
        PatternFamily.ContractingTriangle => "contracting triangle",
        PatternFamily.BarrierTriangle => "barrier triangle",
        PatternFamily.ExpandingTriangle => "expanding triangle",
        PatternFamily.ContractingDiagonal => "contracting diagonal",
        PatternFamily.ExpandingDiagonal => "expanding diagonal",
        PatternFamily.DoubleThree => "double three",
        PatternFamily.TripleThree => "triple three",
        _ => "pattern",
    };

    private static bool DegreeVisible(SceneOptions options, string degree) =>
        options.VisibleDegrees is null || options.VisibleDegrees.Contains(degree);

    private static string Format(double price, string priceFormat)
    {
        try
        {
            return price.ToString(string.IsNullOrWhiteSpace(priceFormat) ? "0.########" : priceFormat, CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return price.ToString("0.########", CultureInfo.InvariantCulture);
        }
    }
}
