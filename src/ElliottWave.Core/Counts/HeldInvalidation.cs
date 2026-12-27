using System.Globalization;

namespace ElliottWave;

/// <summary>Held invalidation from the phase table. A phase change may replace the level. One phase does not loosen it.</summary>
public static class HeldInvalidation
{
    public static bool IsOpen(Pattern pattern) =>
        pattern.Phase != PatternPhase.Complete
        || pattern.Status == PivotStatus.Developing
        || pattern.End.IsDeveloping;

    public static bool Touched(Pattern pattern, double price) => LiveRules.Touched(pattern, price);

    public static bool BarTouched(Pattern pattern, Bar bar)
    {
        if (!double.IsFinite(pattern.InvalidationPrice))
            return false;

        double extreme = pattern.Direction == WaveDirection.Bullish ? bar.Low : bar.High;
        return Touched(pattern, extreme);
    }

    public static double BarTouchPrice(Pattern pattern, Bar bar) =>
        pattern.Direction == WaveDirection.Bullish ? bar.Low : bar.High;

    public static Pattern KeepOrReplace(Pattern pattern, double storedPrice, string storedRule, bool phaseChanged)
    {
        if (!double.IsFinite(pattern.InvalidationPrice))
            return pattern;
        if (phaseChanged || !double.IsFinite(storedPrice))
            return pattern;

        bool looser = pattern.Direction == WaveDirection.Bullish
            ? pattern.InvalidationPrice < storedPrice - PriceMath.Epsilon(storedPrice)
            : pattern.InvalidationPrice > storedPrice + PriceMath.Epsilon(storedPrice);
        if (!looser)
            return pattern;

        return pattern with
        {
            InvalidationPrice = storedPrice,
            InvalidationRule = string.IsNullOrEmpty(storedRule) ? pattern.InvalidationRule : storedRule,
        };
    }

    public static string PhaseMove(double oldPrice, double newPrice, PatternPhase phase) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Held invalidation moved from {oldPrice:0.########} to {newPrice:0.########} at {phase}.");

    public static string Ended(double touchedPrice) =>
        string.Create(CultureInfo.InvariantCulture, $"The held count ended at {touchedPrice:0.########}.");
}
