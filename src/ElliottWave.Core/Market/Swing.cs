namespace ElliottWave;

public enum SwingKind
{
    Low,
    High,
}

/// <summary>
/// A confirmed or still-developing zigzag pivot.
/// The last swing of a series is developing until price reverses by the threshold.
/// </summary>
public readonly record struct Swing(
    int Sequence,
    int BarIndex,
    DateTime TimeUtc,
    double Price,
    SwingKind Kind,
    bool IsDeveloping,
    bool Forced = false)
{
    public double X => BarIndex;
}
