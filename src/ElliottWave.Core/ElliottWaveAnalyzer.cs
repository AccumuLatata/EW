namespace ElliottWave;

public sealed record AnalysisRequest(
    int AtrLength,
    double AtrMultiple,
    int WindowBars,
    int MaxSwingStep,
    int Depth = Degree.DefaultDepth,
    string AnchorDegree = Degree.Minute,
    double TickSize = 0.01,
    bool LastBarForming = false,
    DateTime? PinnedOriginUtc = null,
    IReadOnlyList<DateTime>? ForcedPivotUtc = null,
    BiasMode Bias = BiasMode.Off,
    IReadOnlyList<Bar>? HigherTimeframeBars = null,
    AnalysisProfile Profile = AnalysisProfile.Orthodox,
    bool StrictS1 = false,
    bool StrictS2 = false,
    bool StrictS3 = false,
    bool StrictS4 = false,
    bool StrictS5 = false)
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
        IReadOnlyList<Swing> detected = ZigZag.Detect(
            bars,
            Atr.Reversal(bars, request.AtrLength, request.AtrMultiple),
            lastBarConfirms: !request.LastBarForming);
        IReadOnlyList<Swing> swings = ForcedPivots.Apply(bars, detected, request.ForcedPivotUtc, out string? forcedNotice);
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
        found = StrictProfile.Apply(found, request);
        if (request.PinnedOriginUtc is DateTime pinned)
            found.RemoveAll(pattern => pattern.Origin.TimeUtc != pinned);

        int latestSwing = swings.Count == 0 ? -1 : swings[^1].BarIndex;
        double latestPrice = swings.Count == 0 ? double.NaN : swings[^1].Price;
        if (request.PinnedOriginUtc is DateTime pinnedOrigin && found.Count == 0)
            return new AnalysisRun(new CountSet(null, null, "Pinned origin admits no valid count."), swings);

        Pattern? higher = HigherPrimary(request);
        CountSet chosen = PatternRank.Choose(
            found,
            bars[^1].Close,
            latestSwing,
            latestPrice,
            request.Bias,
            higher);
        string? notice = capped ? NestedSearch.SwingCapNotice : null;
        if (request.PinnedOriginUtc is DateTime pinnedAt)
            notice = Join(notice, "Origin pinned at " + pinnedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture) + ".");
        if (request.Bias != BiasMode.Off)
            notice = Join(notice, BiasSentence(request.Bias, higher));
        if (!string.IsNullOrEmpty(forcedNotice))
            notice = Join(notice, forcedNotice);
        if (notice is not null)
            chosen = chosen with { Notice = notice };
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

    private static Pattern? HigherPrimary(AnalysisRequest request)
    {
        if (request.Bias == BiasMode.Off || request.HigherTimeframeBars is null)
            return null;
        IReadOnlyList<Bar> closed = Trend.WithoutFormingBar(request.HigherTimeframeBars);
        if (closed.Count == 0)
            return null;
        var higher = request with
        {
            Depth = 2,
            Bias = BiasMode.Off,
            HigherTimeframeBars = null,
            WindowBars = Math.Max(closed.Count, 1),
            LastBarForming = false,
            PinnedOriginUtc = null,
            ForcedPivotUtc = null,
        };
        return Analyze(closed, higher).Primary;
    }

    private static string BiasSentence(BiasMode bias, Pattern? higher)
    {
        string family = higher is null ? "missing" : higher.Family.ToString();
        return $"Bias {bias}, higher timeframe {family}, implied trend {Trend.Of(higher)}.";
    }

    private static string Join(string? left, string right) =>
        string.IsNullOrEmpty(left) ? right : left + "\n" + right;

    public static IReadOnlyList<Swing> RetainRecent(IReadOnlyList<Swing> swings)
    {
        ArgumentNullException.ThrowIfNull(swings);
        return swings.Count <= ImpulseScanner.DefaultMaxSwings
            ? swings
            : swings.Skip(swings.Count - ImpulseScanner.DefaultMaxSwings).ToArray();
    }
}
