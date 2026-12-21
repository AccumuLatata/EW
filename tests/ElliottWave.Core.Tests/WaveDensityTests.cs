using Xunit;

namespace ElliottWave.Tests;

public class WaveDensityTests
{
    [Fact]
    public void Short_lower_degree_wave_is_omitted_from_paint()
    {
        Assert.False(WaveDensity.PaintSegment(20, highestPaintedDegree: false, waveLinesShown: true, minimum: 28));
    }

    [Fact]
    public void Top_degree_wave_stays_when_short()
    {
        Assert.True(WaveDensity.PaintSegment(20, highestPaintedDegree: true, waveLinesShown: true, minimum: 28));
    }

    [Fact]
    public void Wave_lines_off_omits_impulse_segments()
    {
        Assert.False(WaveDensity.PaintSegment(80, highestPaintedDegree: true, waveLinesShown: false, minimum: 28));
        Assert.False(WaveDensity.PaintSegment(20, highestPaintedDegree: false, waveLinesShown: false, minimum: 28));
    }

    [Fact]
    public void Shared_pivot_label_stays_when_one_segment_stays()
    {
        var label = new ChartLabel(new DateTime(2024, 1, 2, 14, 5, 0, DateTimeKind.Utc), 190, "(w)", true, Degree: "Minuette", BarIndex: 5);
        var omitted = new ChartLine(StrokeKind.Impulse, label.Time.AddMinutes(-2), 140, label.Time, 190, "", Bar1: 4, Bar2: 5, Degree: "Minuette");
        var stays = new ChartLine(StrokeKind.Impulse, label.Time, 190, label.Time.AddMinutes(3), 150, "", Bar1: 5, Bar2: 8, Degree: "Minuette");
        Assert.True(WaveDensity.Adjoins(label, omitted));
        Assert.True(WaveDensity.Adjoins(label, stays));
        Assert.Equal([true], WaveDensity.KeepLabels([label], [stays]));
    }
}
