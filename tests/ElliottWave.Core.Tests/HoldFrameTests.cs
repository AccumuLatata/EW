using Xunit;

namespace ElliottWave.Tests;

[Collection("SharedCounts")]
public class HoldFrameTests
{
    [Fact]
    public void Lower_count_outside_the_mapped_frame_stays_held_and_is_marked()
    {
        SharedCounts.Clear();
        Bar[] bars = Points(HeldImpulse);
        var cache = new AnalysisCache();
        cache.OnBarClose(Points(CleanImpulse), Depth1(), "TEST", "1m");
        Pattern impulse = LatticeImpulse(cache.Counts, 0, 5);
        Assert.True(cache.TryHoldShown(CountPicker.Name(cache.Counts.Members.First(member => ReferenceEquals(member.Count, impulse) || member.Count.Origin.BarIndex == 0 && member.Count.End.BarIndex == 5 && member.Family == PatternFamily.Impulse)), "TEST", "1m", Points(CleanImpulse)[^1].TimeUtc));
        cache.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.NotNull(cache.Counts.Held);
        string heldId = cache.Counts.Held.Id;

        DateTime higherOrigin = bars[2].TimeUtc;
        var frame = new HeldFrame(
            "higher",
            "TEST",
            "5m",
            TimeSpan.FromMinutes(5),
            1,
            bars[^1].TimeUtc,
            "Minor",
            [
                new HeldPivot(higherOrigin, SwingKind.Low, bars[2].Low),
                new HeldPivot(bars[5].TimeUtc, SwingKind.High, bars[5].High),
                new HeldPivot(bars[6].TimeUtc, SwingKind.Low, bars[6].Low),
            ]);
        SharedCounts.PublishFrame(frame);

        string? notice = HigherFrame.Notice(cache.Counts.Held, bars, "5m", SharedCounts.ReadFrame("TEST", "5m"));
        Assert.Equal(HigherFrame.Outside, notice);
        Assert.NotNull(cache.Counts.Held);
        Assert.Equal(heldId, cache.Counts.Held.Id);
        Assert.StartsWith("Held", HoldLabel.Name(cache.Counts), StringComparison.Ordinal);

        HeldCount held = cache.Counts.Held;
        HeldPivot openEnd = held.Tree.Pivots[^1];
        var covering = new HeldFrame(
            "higher",
            "TEST",
            "5m",
            TimeSpan.FromMinutes(1),
            2,
            bars[^1].TimeUtc,
            "Minor",
            held.Tree.Pivots);
        Assert.Null(HigherFrame.Notice(held, bars, "5m", covering));
        DateTime mappedEnd = bars[4].TimeUtc;
        var higherBar = new HeldFrame(
            "higher",
            "TEST",
            "5m",
            TimeSpan.FromMinutes(5),
            3,
            bars[^1].TimeUtc,
            "Minor",
            [
                new HeldPivot(bars[0].TimeUtc, SwingKind.Low, bars[0].Low),
                new HeldPivot(bars[1].TimeUtc, SwingKind.High, bars[1].High),
                new HeldPivot(mappedEnd, SwingKind.Low, bars[4].Low),
            ],
            [bars[0].TimeUtc.AddMinutes(5), bars[1].TimeUtc.AddMinutes(5), bars[4].TimeUtc.AddMinutes(5)]);
        var afterMappedEnd = held with
        {
            Tree = held.Tree with
            {
                Pivots =
                [
                    held.Tree.Pivots[0] with { TimeUtc = bars[1].TimeUtc },
                    held.Tree.Pivots[^2] with { TimeUtc = bars[2].TimeUtc },
                    held.Tree.Pivots[^1] with { TimeUtc = bars[6].TimeUtc },
                ],
            },
        };
        Assert.Equal(HigherFrame.Outside, HigherFrame.Notice(afterMappedEnd, bars, "5m", higherBar));
        Bar[] lateHistory = bars.Where(bar => bar.TimeUtc >= bars[6].TimeUtc).ToArray();
        Assert.Equal(HigherFrame.Outside, HigherFrame.Notice(afterMappedEnd, lateHistory, "5m", higherBar));
        Assert.Equal(held.Id, cache.Counts.Held.Id);
    }

    [Fact]
    public void Missing_higher_frame_is_named_only_while_held()
    {
        SharedCounts.Clear();
        Bar[] bars = Points(HeldImpulse);
        var held = new AnalysisCache();
        held.OnBarClose(Points(CleanImpulse), Depth1(), "TEST", "1m");
        Assert.True(held.TryHoldShown(CountPicker.Name(LatticeMemberOf(held.Counts)), "TEST", "1m", Points(CleanImpulse)[^1].TimeUtc));
        held.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.NotNull(held.Counts.Held);
        Assert.Equal(HigherFrame.Missing, HigherFrame.Notice(held.Counts.Held, bars, "5m", HigherFrame.Current("TEST", "5m", null)));
        Assert.True(held.HoldRevision > 0);
        var snapshot = new HeldFrame("higher", "TEST", "5m", TimeSpan.FromMinutes(5), 1, bars[^1].TimeUtc, "Minor", held.Counts.Held.Tree.Pivots);
        Assert.Equal(snapshot, HigherFrame.Current("TEST", "5m", snapshot));
        proposalPublish(bars);
        Assert.Null(HigherFrame.Current("TEST", "5m", snapshot));
        SharedCounts.Clear();
        SharedCounts.Publish("TEST", "5m", held.Counts, CountSlot.Primary);
        Assert.Null(HigherFrame.Current("TEST", "5m", snapshot));
        Assert.Equal(HigherFrame.Missing, HigherFrame.Notice(held.Counts.Held, bars, "5m", HigherFrame.Current("TEST", "5m", snapshot)));

        var proposal = new AnalysisCache();
        proposal.OnBarClose(bars, Depth1(), "TEST", "1m");
        Assert.Null(proposal.Counts.Held);
        Assert.Null(HigherFrame.Notice(proposal.Counts.Held, bars, "5m", null));
        Assert.Equal("Proposal", HoldLabel.Name(proposal.Counts));

        string indicator = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("Frame period", indicator, StringComparison.Ordinal);
        Assert.Contains("Frame snapshot", indicator, StringComparison.Ordinal);
        Assert.Contains("HigherFrame.Notice", indicator, StringComparison.Ordinal);
        int frameNotice = indicator.IndexOf("private string? FrameNotice()", StringComparison.Ordinal);
        int periodDuration = indicator.IndexOf("private TimeSpan PeriodDuration()", StringComparison.Ordinal);
        Assert.True(frameNotice >= 0 && periodDuration > frameNotice);
        Assert.DoesNotContain("HigherBars()", indicator[frameNotice..periodDuration], StringComparison.Ordinal);
    }

    private static void proposalPublish(Bar[] bars)
    {
        var proposal = new AnalysisCache();
        proposal.OnBarClose(bars, Depth1(), "TEST", "1m");
        SharedCounts.Publish("TEST", "5m", proposal.Counts, CountSlot.Primary);
    }

    private static LatticeMember LatticeMemberOf(CountSet counts) =>
        counts.Members.First(member =>
            member.Family == PatternFamily.Impulse
            && member.Count.Origin.BarIndex == 0
            && member.Count.End.BarIndex == 5
            && member.Count.Pivots.Count == 6);

    private static Pattern LatticeImpulse(CountSet counts, int origin, int end)
    {
        LatticeMember member = LatticeMemberOf(counts);
        Assert.Equal(origin, member.Count.Origin.BarIndex);
        Assert.Equal(end, member.Count.End.BarIndex);
        return member.Count;
    }

    private static AnalysisRequest Depth1() => new(3, 0.05, 400, 5, 1, Degree.Minute);

    private static readonly double[] CleanImpulse = [100, 120, 110, 160, 145, 175];

    private static readonly double[] HeldImpulse = [100, 120, 110, 160, 145, 175, 168, 182];

    private static Bar[] Points(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
