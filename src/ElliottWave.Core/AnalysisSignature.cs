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
        int higherMultiple = 15,
        AnalysisProfile profile = AnalysisProfile.Orthodox,
        bool strictS1 = false,
        bool strictS2 = false,
        bool strictS3 = false,
        bool strictS4 = false,
        bool strictS5 = false,
        string deepenOriginUtc = "",
        string deepenEndUtc = "",
        string deepenSlot = "",
        string deepenFamily = "",
        bool logScale = false,
        bool analystMode = false,
        string analystFamily = "",
        string analystPivots = "",
        string spanStartUtc = "",
        string spanEndUtc = "",
        string holdId = "",
        int holdRevision = 0) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{atrLength}|{atrMultiple}|{windowBars}|{maxSwingStep}|{anchorDegree}|{depth}|{preset}|{windowMode}|{sessionStart}|{sessionEnd}|{sessionTimeZone}|{tickSize}|{barCount}|{pinnedOriginUtc}|{forcedPivotsUtc}|{bias}|{higherMultiple}|{profile}|{strictS1}|{strictS2}|{strictS3}|{strictS4}|{strictS5}|{deepenOriginUtc}|{deepenEndUtc}|{deepenSlot}|{deepenFamily}|{logScale}|{analystMode}|{analystFamily}|{analystPivots}|{spanStartUtc}|{spanEndUtc}|{holdId}|{holdRevision}");

    public static bool Changed(string previous, string next) => !string.Equals(previous, next, StringComparison.Ordinal);
}
