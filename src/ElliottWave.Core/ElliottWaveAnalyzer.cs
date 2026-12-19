namespace ElliottWave;

public sealed record AnalysisRequest(
    int AtrLength,
    double AtrMultiple,
    int WindowBars,
    int MaxSwingStep,
    int Depth = Degree.DefaultDepth,
    string AnchorDegree = Degree.Minute,
    double TickSize = 0.01,
    bool LastBarForming = false)
{
    public const int MinSwingStep = 1;
    public const int MaxSwingStepLimit = 11;

    public static AnalysisRequest Default { get; } = new(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep);

    public AnalysisRequest()
        : this(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep)
    {
    }

    public int ClampedSwingStep => Math.Clamp(MaxSwingStep, MinSwingStep, MaxSwingStepLimit);

    public int ClampedDepth => Math.Clamp(Depth, 1, Degree.MaxDepth);
}

public readonly record struct AnalysisRun(CountSet Counts, IReadOnlyList<Swing> Swings);

public static class ElliottWaveAnalyzer
{
    public static CountSet Analyze(IReadOnlyList<Bar> bars, AnalysisRequest? request = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        request ??= AnalysisRequest.Default;
        if (bars.Count == 0)
            return CountSet.Empty;

        return Run(bars, request).Counts;
    }

    public static AnalysisRun Run(IReadOnlyList<Bar> bars, AnalysisRequest? request = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        request ??= AnalysisRequest.Default;
        if (bars.Count == 0)
            return new AnalysisRun(CountSet.Empty, []);

        // ATR and the zigzag see every bar. The window only drops hypotheses that ended before it.
        IReadOnlyList<Swing> swings = ZigZag.Detect(
            bars,
            Atr.Reversal(bars, request.AtrLength, request.AtrMultiple),
            lastBarConfirms: !request.LastBarForming);
        bool capped = swings.Count > ImpulseScanner.DefaultMaxSwings;
        IReadOnlyList<Swing> kept = RetainRecent(swings);
        var found = ImpulseScanner.Find(bars, kept, request.ClampedSwingStep);
        found.AddRange(CorrectiveScanner.Find(bars, kept, request.ClampedSwingStep));
        found.AddRange(TriangleScanner.Find(kept, request.ClampedSwingStep, found));
        found.AddRange(DiagonalScanner.Find(kept, request.ClampedSwingStep));
        string anchor = Degree.Normalize(request.AnchorDegree);
        List<Pattern> scanned = found;
        found = NestedSearch.Complete(
            bars,
            kept,
            found,
            request.ClampedDepth,
            anchor);
        double[] atr = Atr.Wilder(bars, Math.Max(1, request.AtrLength));
        double lastAtr = atr.Length == 0 ? 0 : atr[^1];
        found = GuidelinePass.Apply(found, request.TickSize, lastAtr);
        int latestBar = bars[^1].Index;
        List<Pattern> childPool = Flatten(found);
        childPool.AddRange(scanned);
        List<Pattern> phases = PhaseBuilder.Build(bars, kept, anchor, latestBar, request.ClampedDepth, childPool);
        for (int i = 0; i < phases.Count; i++)
            phases[i] = PhaseScore.Apply(phases[i], bars);
        phases = GuidelinePass.Apply(phases, request.TickSize, lastAtr);
        found.AddRange(phases);
        for (int i = 0; i < found.Count; i++)
            found[i] = LiveRules.Apply(found[i], request.TickSize, latestBar);

        int windowStart = bars.Count <= request.WindowBars
            ? bars[0].Index
            : bars[bars.Count - request.WindowBars].Index;
        found.RemoveAll(pattern => pattern.End.BarIndex < windowStart);

        int latestSwing = swings.Count == 0 ? -1 : swings[^1].BarIndex;
        double latestPrice = swings.Count == 0 ? double.NaN : swings[^1].Price;
        CountSet chosen = PatternRank.Choose(found, bars[^1].Close, latestSwing, latestPrice);
        if (capped)
            chosen = chosen with { Notice = NestedSearch.SwingCapNotice };
        return new AnalysisRun(chosen, swings);
    }

    private static List<Pattern> Flatten(IReadOnlyList<Pattern> patterns)
    {
        var all = new List<Pattern>();
        foreach (Pattern pattern in patterns)
            Walk(pattern, all);
        return all;
    }

    private static void Walk(Pattern pattern, List<Pattern> all)
    {
        all.Add(pattern);
        foreach (Pattern child in pattern.Children)
            Walk(child, all);
    }

    public static IReadOnlyList<Swing> RetainRecent(IReadOnlyList<Swing> swings)
    {
        ArgumentNullException.ThrowIfNull(swings);
        return swings.Count <= ImpulseScanner.DefaultMaxSwings
            ? swings
            : swings.Skip(swings.Count - ImpulseScanner.DefaultMaxSwings).ToArray();
    }
}
