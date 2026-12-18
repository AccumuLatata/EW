namespace ElliottWave;

public sealed record AnalysisRequest(
    int AtrLength,
    double AtrMultiple,
    int WindowBars,
    int MaxSwingStep,
    int Depth = Degree.DefaultDepth,
    string AnchorDegree = Degree.Minute,
    double TickSize = 0.01)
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

public static class ElliottWaveAnalyzer
{
    public static CountSet Analyze(IReadOnlyList<Bar> bars, AnalysisRequest? request = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        request ??= AnalysisRequest.Default;
        if (bars.Count == 0)
            return CountSet.Empty;

        IReadOnlyList<Bar> window = bars.Count <= request.WindowBars
            ? bars
            : bars.Skip(bars.Count - request.WindowBars).ToArray();

        IReadOnlyList<Swing> swings = ZigZag.Detect(window, Atr.Reversal(window, request.AtrLength, request.AtrMultiple));
        bool capped = swings.Count > ImpulseScanner.DefaultMaxSwings;
        IReadOnlyList<Swing> kept = RetainRecent(swings);
        var found = ImpulseScanner.Find(window, kept, request.ClampedSwingStep);
        found.AddRange(CorrectiveScanner.Find(window, kept, request.ClampedSwingStep));
        found.AddRange(TriangleScanner.Find(kept, request.ClampedSwingStep, found));
        found.AddRange(DiagonalScanner.Find(kept, request.ClampedSwingStep));
        found = NestedSearch.Complete(
            window,
            kept,
            found,
            request.ClampedDepth,
            Degree.Normalize(request.AnchorDegree));
        double[] atr = Atr.Wilder(window, Math.Max(1, request.AtrLength));
        double lastAtr = atr.Length == 0 ? 0 : atr[^1];
        found = GuidelinePass.Apply(found, request.TickSize, lastAtr);
        CountSet chosen = PatternRank.Choose(found);
        return capped ? chosen with { Notice = NestedSearch.SwingCapNotice } : chosen;
    }

    public static IReadOnlyList<Swing> RetainRecent(IReadOnlyList<Swing> swings)
    {
        ArgumentNullException.ThrowIfNull(swings);
        return swings.Count <= ImpulseScanner.DefaultMaxSwings
            ? swings
            : swings.Skip(swings.Count - ImpulseScanner.DefaultMaxSwings).ToArray();
    }
}
