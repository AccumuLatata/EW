namespace ElliottWave;

/// <summary>Trader hold and release. A hold is never applied automatically.</summary>
public static class HoldAction
{
    public const string NoInvalidation = "This count has no invalidation.";

    public static bool CanHold(Pattern? count) =>
        count is not null && double.IsFinite(count.InvalidationPrice);

    public static HeldCount? TryHold(Pattern? shown, string symbol, string period, DateTime holdTimeUtc, out string notice, double? visitAtr = null, AnalysisRequest? request = null)
    {
        notice = "";
        if (!CanHold(shown))
        {
            notice = NoInvalidation;
            return null;
        }

        return HeldCount.FromPattern(shown!, symbol, period, holdTimeUtc, visitAtr, request);
    }
}
