using Xunit;

namespace ElliottWave.Tests;

public class PinTests
{
    [Fact]
    public void Pinned_origin_is_respected()
    {
        Bar[] bars = Series();
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        CountSet open = ElliottWaveAnalyzer.Analyze(bars, request);
        Assert.NotNull(open.Primary);
        CountSet pinned = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = open.Primary.Origin.TimeUtc });
        Assert.NotNull(pinned.Primary);
        Assert.Equal(open.Primary.Origin.TimeUtc, pinned.Primary.Origin.TimeUtc);
        Assert.Contains("Origin pinned", pinned.Notice ?? "", StringComparison.Ordinal);

        CountSet missed = ElliottWaveAnalyzer.Analyze(bars, request with { PinnedOriginUtc = DateTime.UnixEpoch.AddYears(5) });
        Assert.Null(missed.Primary);
        Assert.Null(missed.Alternate);
        Assert.Equal("Pinned origin admits no valid count.", missed.Notice);
    }

    [Fact]
    public void Forced_pivot_creates_a_swing_the_threshold_would_not()
    {
        DateTime first = DateTime.UnixEpoch;
        DateTime middle = first.AddMinutes(1);
        DateTime later = first.AddMinutes(2);
        DateTime last = first.AddMinutes(3);
        Bar[] bars =
        [
            new(0, first, 100, 100, 100, 100, 1),
            new(1, middle, 100, 101, 100, 101, 1),
            new(2, later, 101, 101, 99, 99, 1),
            new(3, last, 99, 130, 99, 130, 1),
        ];
        IReadOnlyList<Swing> plain = ZigZag.Detect(bars, 50);
        Assert.DoesNotContain(plain, swing => swing.BarIndex == 1);
        IReadOnlyList<Swing> forced = ForcedPivots.Apply(bars, plain, [middle], out string? notice);
        Assert.Null(notice);
        Assert.Contains(forced, swing => swing.BarIndex == 1 && swing.Forced);

        var rejectedSwings = new Swing[]
        {
            new(0, 0, first, 100, SwingKind.Low, false),
            new(1, 2, later, 120, SwingKind.High, false),
        };
        IReadOnlyList<Swing> rejected = ForcedPivots.Apply(bars, rejectedSwings, [middle], out string? reason);
        Assert.DoesNotContain(rejected, swing => swing.BarIndex == 1);
        Assert.Contains("breaks alternation", reason ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Unpinned_run_matches_the_request_without_a_pin()
    {
        Bar[] bars = Series();
        var request = new AnalysisRequest(3, 0.4, 50, 5, 1);
        CountSet plain = ElliottWaveAnalyzer.Analyze(bars, request);
        CountSet again = ElliottWaveAnalyzer.Analyze(bars, request with { ForcedPivotUtc = [], PinnedOriginUtc = null });
        Assert.Equal(plain.Primary?.Family, again.Primary?.Family);
        Assert.Equal(plain.Primary?.Origin.BarIndex, again.Primary?.Origin.BarIndex);
        Assert.Equal(plain.Primary?.NormalizedScore, again.Primary?.NormalizedScore);
        Assert.Equal(plain.Alternate?.Family, again.Alternate?.Family);
    }

    private static Bar[] Series() =>
    [
        Bar.Point(0, 100),
        Bar.Point(1, 120),
        Bar.Point(2, 110),
        Bar.Point(3, 160),
        Bar.Point(4, 145),
        Bar.Point(5, 175),
    ];
}
