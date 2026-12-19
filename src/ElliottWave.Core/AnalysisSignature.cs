namespace ElliottWave;

/// <summary>
/// The indicator calls Analyze only when this string changes.
/// Display toggles are not part of it.
/// </summary>
public static class AnalysisSignature
{
    public static string Build(
        int atrLength,
        double atrMultiple,
        int windowBars,
        int maxSwingStep,
        string anchorDegree,
        int depth,
        ChartPreset preset,
        WindowMode windowMode,
        string sessionStart,
        string sessionEnd,
        string sessionTimeZone,
        double tickSize,
        int barCount,
        string pinnedOriginUtc = "",
        string forcedPivotsUtc = "",
        BiasMode bias = BiasMode.Off,
        int higherMultiple = 15) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{atrLength}|{atrMultiple}|{windowBars}|{maxSwingStep}|{anchorDegree}|{depth}|{preset}|{windowMode}|{sessionStart}|{sessionEnd}|{sessionTimeZone}|{tickSize}|{barCount}|{pinnedOriginUtc}|{forcedPivotsUtc}|{bias}|{higherMultiple}");

    public static bool Changed(string previous, string next) => !string.Equals(previous, next, StringComparison.Ordinal);
}
