namespace ElliottWave;

public sealed record AnalyzerSettings(int AtrLength, double AtrMultiple, int WindowBars, int MaxSwingStep)
{
    public static AnalyzerSettings Default { get; } = new(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep);

    public AnalyzerSettings()
        : this(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep)
    {
    }
}

public static class ElliottWaveAnalyzer
{
    public static CountSelection Analyze(IReadOnlyList<Bar> bars, AnalyzerSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        settings ??= AnalyzerSettings.Default;
        if (bars.Count == 0)
            return CountSelection.Empty;

        IReadOnlyList<Bar> window = bars.Count <= settings.WindowBars
            ? bars
            : bars.Skip(bars.Count - settings.WindowBars).ToArray();

        IReadOnlyList<Swing> swings = ZigZag.Detect(window, Atr.Reversal(window, settings.AtrLength, settings.AtrMultiple));
        return ImpulseScanner.Select(window, swings, settings.MaxSwingStep);
    }
}
