namespace ElliottWave;

/// <summary>One OHLCV bar. <see cref="Index"/> is the position in the series the analyzer was given.</summary>
public readonly record struct Bar(
    int Index,
    DateTime TimeUtc,
    double Open,
    double High,
    double Low,
    double Close,
    double Volume)
{
    public static Bar Point(int index, double price, DateTime? timeUtc = null) =>
        new(index, timeUtc ?? DateTime.UnixEpoch.AddMinutes(index), price, price, price, price, 0);
}
