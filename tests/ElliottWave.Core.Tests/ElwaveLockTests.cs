using System.Globalization;
using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// E-01 baseline locks. Later pull requests may change only the assertion
/// named in docs/elwave-plan.md.
/// </summary>
public class ElwaveLockTests
{
    [Fact]
    public void Nested_impulse_baseline_is_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());

        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.Impulse, counts.Primary.Family);
        Assert.Equal("Minuette", counts.Primary.Degree);
        Assert.Equal(0, counts.Primary.Origin.BarIndex);
        Assert.Equal(21, counts.Primary.End.BarIndex);
        Assert.Equal(
            [0, 5, 8, 13, 16, 21],
            counts.Primary.Pivots.Select(pivot => pivot.BarIndex).ToArray());
        Assert.NotEmpty(counts.Primary.Children);
        Assert.NotNull(counts.Alternate);
        Assert.Equal(PatternFamily.DoubleZigzag, counts.Alternate.Family);
    }

    [Fact]
    public void Long_swing_baseline_is_locked()
    {
        Bar[] bars = LongSwing();
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, 14, 1.5));
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, LongRequest());

        Assert.Equal(214, swings.Count);
        Assert.NotNull(counts.Primary);
        Assert.Equal(PatternFamily.ContractingTriangle, counts.Primary.Family);
        Assert.Equal(1598, counts.Primary.Origin.BarIndex);
        Assert.Equal(1999, counts.Primary.End.BarIndex);
        Assert.Equal("Subminuette", counts.Primary.Degree);
        Assert.Contains(NestedSearch.SwingCapNotice, counts.Notice ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Rare_family_baseline_is_recorded()
    {
        CountSet longSwing = ElliottWaveAnalyzer.Analyze(LongSwing(), LongRequest());
        CountSet rare = ElliottWaveAnalyzer.Analyze(RareSine(), AnalysisRequest.Default);

        Assert.NotNull(longSwing.Primary);
        Assert.True(Enum.IsDefined(longSwing.Primary.Family));
        Assert.True(double.IsFinite(longSwing.Primary.NormalizedScore));
        Assert.NotNull(rare.Primary);
        Assert.True(Enum.IsDefined(rare.Primary.Family));
        Assert.True(double.IsFinite(rare.Primary.NormalizedScore));
    }

    [Theory]
    [InlineData("NestedImpulse")]
    [InlineData("CleanImpulse")]
    [InlineData("DeclineThenCorrection")]
    [InlineData("GapImpulse")]
    [InlineData("SuffixZigzag")]
    public void Corpus_baseline_primary_is_locked(string name)
    {
        Dictionary<string, string> reading = ReadReading(name);
        foreach (string field in new[] { "baseline.family", "baseline.degree", "baseline.origin", "baseline.end", "baseline.invalidation", "baseline.next" })
            Assert.False(string.IsNullOrWhiteSpace(reading[field]), field);
        double[] prices = ReadBars(name);
        int gapAfter = reading.TryGetValue("gapAfter", out string? gap) ? int.Parse(gap, CultureInfo.InvariantCulture) : -1;
        int depth = int.Parse(reading["depth"], CultureInfo.InvariantCulture);
        Bar[] bars = Points(prices, gapAfter);
        CountSet counts = ElliottWaveAnalyzer.Analyze(bars, new AnalysisRequest(3, 0.05, 400, 5, depth, reading["anchor"]));

        Assert.NotNull(counts.Primary);
        Assert.Equal(Enum.Parse<PatternFamily>(reading["baseline.family"]), counts.Primary.Family);
        Assert.Equal(int.Parse(reading["baseline.origin"], CultureInfo.InvariantCulture), counts.Primary.Origin.BarIndex);
        Assert.Equal(int.Parse(reading["baseline.end"], CultureInfo.InvariantCulture), counts.Primary.End.BarIndex);
        if (name == "NestedImpulse")
        {
            Assert.Equal("Impulse", reading["intended.family"]);
            Assert.Equal("Minuette", reading["intended.degree"]);
            Assert.Equal("0", reading["intended.origin"]);
            Assert.Equal("21", reading["intended.end"]);
            Assert.Equal("190", reading["intended.invalidation"]);
            Assert.Equal("the pattern is complete, and the next structure is a bearish correction", reading["intended.next"]);
            Assert.Equal(reading["intended.family"], reading["baseline.family"]);
            Assert.Equal(reading["intended.origin"], reading["baseline.origin"]);
            Assert.Equal(reading["intended.end"], reading["baseline.end"]);
        }
    }

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static AnalysisRequest LongRequest() => new(14, 1.5, 2000, 5, 3, Degree.Minute);

    private static Bar[] LongSwing()
    {
        var bars = new Bar[2000];
        for (int i = 0; i < bars.Length; i++)
        {
            double price = 100 + Math.Sin(i / 3.0) * 8 + (i % 17) * 0.15;
            bars[i] = Bar.Point(i, price);
        }

        return bars;
    }

    private static Bar[] RareSine()
    {
        var prices = new double[400];
        for (int i = 0; i < prices.Length; i++)
            prices[i] = 100 + Math.Sin(i / 4.0) * 6 + i * 0.05;
        return Points(prices);
    }

    private static Bar[] Points(double[] prices, int gapAfter = -1)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            if (gapAfter >= 0 && i == gapAfter + 1)
                time = bars[gapAfter].TimeUtc.AddDays(2);
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }

    private static double[] ReadBars(string name)
    {
        string text = File.ReadAllText(CorpusFile(name + ".bars")).Trim();
        return text.Split(',').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
    }

    private static Dictionary<string, string> ReadReading(string name)
    {
        var reading = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in File.ReadAllLines(CorpusFile(name + ".reading")))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            int split = line.IndexOf('=');
            Assert.True(split > 0, line);
            reading[line[..split]] = line[(split + 1)..];
        }

        return reading;
    }

    private static string CorpusFile(string file)
    {
        string? directory = AppContext.BaseDirectory;
        while (directory is not null)
        {
            string candidate = Path.Combine(directory, "tests", "corpus", file);
            if (File.Exists(candidate))
                return candidate;
            directory = Directory.GetParent(directory)?.FullName;
        }

        throw new FileNotFoundException(file);
    }
}
