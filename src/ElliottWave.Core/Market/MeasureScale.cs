namespace ElliottWave;

/// <summary>
/// Analysis measurement scale for the current Analyze call.
/// Linear is the default. Log scale is request-scoped.
/// </summary>
internal static class MeasureScale
{
    private static readonly AsyncLocal<bool> Current = new();

    public static bool Log => Current.Value;

    public static IDisposable Use(bool log)
    {
        bool previous = Current.Value;
        Current.Value = log;
        return new Restore(previous);
    }

    private sealed class Restore(bool previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
