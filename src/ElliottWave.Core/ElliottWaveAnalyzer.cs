namespace ElliottWave;

public sealed record AnalysisRequest(int AtrLength, double AtrMultiple, int WindowBars, int MaxSwingStep)
{
    public const int MinSwingStep = 1;
    public const int MaxSwingStepLimit = 11;

    public static AnalysisRequest Default { get; } = new(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep);

    public AnalysisRequest()
        : this(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep)
    {
    }

    public int ClampedSwingStep => Math.Clamp(MaxSwingStep, MinSwingStep, MaxSwingStepLimit);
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
        IReadOnlyList<Swing> capped = swings.Count <= ImpulseScanner.DefaultMaxSwings
            ? swings
            : swings.Skip(swings.Count - ImpulseScanner.DefaultMaxSwings).ToArray();
        var found = ImpulseScanner.Find(window, capped, request.ClampedSwingStep);
        found.AddRange(CorrectiveScanner.Find(window, capped, request.ClampedSwingStep));
        found.AddRange(TriangleScanner.Find(capped, request.ClampedSwingStep, found));
        found.AddRange(DiagonalScanner.Find(capped, request.ClampedSwingStep));
        return PatternRank.Choose(found);
    }
}
