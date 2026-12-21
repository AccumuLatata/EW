namespace ElliottWave;

/// <summary>
/// Paint decisions for wave lines and the labels those lines carry.
/// Pixel length is supplied by the chart. This helper does not measure text or call Analyze.
/// </summary>
public static class WaveDensity
{
    public const int MinimumWavePixels = 28;

    public static bool PaintSegment(double pixelLength, bool highestPaintedDegree, bool waveLinesShown, double minimum)
    {
        if (!waveLinesShown)
            return false;
        if (highestPaintedDegree)
            return true;
        return pixelLength >= minimum;
    }

    public static bool[] KeepLabels(IReadOnlyList<ChartLabel> labels, IReadOnlyList<ChartLine> paintedSegments)
    {
        var keep = new bool[labels.Count];
        for (int i = 0; i < labels.Count; i++)
        {
            ChartLabel label = labels[i];
            keep[i] = paintedSegments.Any(segment => Adjoins(label, segment));
        }

        return keep;
    }

    public static bool Adjoins(ChartLabel label, ChartLine segment)
    {
        if (segment.Kind != StrokeKind.Impulse)
            return false;
        if (!string.Equals(segment.Degree, label.Degree, StringComparison.Ordinal) || segment.Context != label.Context)
            return false;
        if (label.BarIndex >= 0 && (segment.Bar1 == label.BarIndex || segment.Bar2 == label.BarIndex))
            return true;
        return Endpoint(segment.Time1, segment.Price1, label) || Endpoint(segment.Time2, segment.Price2, label);
    }

    private static bool Endpoint(DateTime time, double price, ChartLabel label) =>
        time == label.Time && price == label.Price;
}
