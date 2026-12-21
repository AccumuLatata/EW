using Xunit;

namespace ElliottWave.Tests;

public class SessionChartTests
{
    [Fact]
    public void Hidden_degree_is_not_painted()
    {
        Pattern count = ImpulseScanner.Select(Bars(100, 120, 110, 160, 145, 175), Swings(100, 120, 110, 160, 145, 175)).Primary!;
        count = count with { Degree = Degree.Minute };
        ChartScene shown = SceneBuilder.Build(count, new SceneOptions(false, false, false));
        ChartScene hidden = SceneBuilder.Build(
            count,
            new SceneOptions(false, false, false, VisibleDegrees: new HashSet<string> { "Minuette" }));

        Assert.NotEmpty(shown.Labels);
        Assert.NotEmpty(shown.Lines);
        Assert.Empty(hidden.Labels);
        Assert.Empty(hidden.Lines);
        Assert.Equal(Degree.Minute, count.Degree);
        Assert.Equal(PatternFamily.Impulse, count.Family);
        Assert.Contains("100.00", SceneBuilder.Describe(count, "0.00"), StringComparison.Ordinal);
    }

    [Fact]
    public void Session_window_does_not_change_a_rule()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        DateTime friday = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 15, 59, 0), zone);
        DateTime close = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 16, 0, 0), zone);
        DateTime overnight = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 20, 0, 0), zone);
        DateTime monday = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 8, 9, 30, 0), zone);
        Bar[] bars =
        [
            new(0, friday, 100, 101, 99, 100, 1),
            new(1, close, 100, 110, 100, 110, 1),
            new(2, overnight, 110, 130, 110, 130, 1),
            new(3, monday, 110, 111, 105, 106, 1),
        ];

        IReadOnlyList<Bar> session = SessionWindow.InSession(bars, new TimeOnly(9, 30), new TimeOnly(16, 0), "America/New_York");
        Assert.DoesNotContain(session, bar => bar.TimeUtc == overnight);
        Assert.Equal(3, session.Count);

        IReadOnlyList<Bar> passed = SessionWindow.Select(bars, WindowMode.RegularSession, new TimeOnly(9, 30), new TimeOnly(16, 0), "America/New_York", out _);
        Assert.Equal([0, 1, 2], passed.Select(bar => bar.Index).ToArray());
        Assert.Equal(1, passed[1].Index - passed[0].Index);

        Bar[] wide = Enumerable.Range(0, SessionWindow.ChartCap + 3).Select(index => Bar.Point(index, 100 + (index % 5))).ToArray();
        IReadOnlyList<Bar> capped = SessionWindow.Select(wide, WindowMode.Chart, new TimeOnly(9, 30), new TimeOnly(16, 0), "America/New_York", out string? notice);
        Assert.Equal(SessionWindow.ChartCap, capped.Count);
        Assert.Equal(SessionWindow.ChartCapNotice, notice);
        var cache = new AnalysisCache();
        cache.OnBarClose(capped, new AnalysisRequest(3, 0.4, SessionWindow.ChartCap, 5, 1), "TEST", "1m");
        cache.ReplaceNotice(notice ?? "");
        Assert.Contains(
            SessionWindow.ChartCapNotice,
            cache.Scene(CountSlot.Primary, new SceneOptions(false, false, true)).Reasoning ?? "",
            StringComparison.Ordinal);

        DateTime at1550 = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 15, 50, 0), zone);
        DateTime at1555 = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 15, 55, 0), zone);
        DateTime at1600 = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 16, 0, 0), zone);
        DateTime after = TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 6, 5, 16, 5, 0), zone);
        Bar[] sessionBars =
        [
            new(0, at1550, 110, 110, 100, 100, 1),
            new(1, at1555, 100, 120, 100, 120, 1),
            new(2, at1600, 120, 120, 100, 100, 1),
            new(3, after, 100, 101, 99, 100, 1),
        ];
        IReadOnlyList<Bar> closed = SessionWindow.Select(sessionBars, WindowMode.RegularSession, new TimeOnly(9, 30), new TimeOnly(16, 0), "America/New_York", out _);
        Assert.False(SessionWindow.LastBarIsForming(sessionBars, closed));
        Assert.Contains(ZigZag.Detect(closed, 10, lastBarConfirms: true), swing => swing.Kind == SwingKind.High && !swing.IsDeveloping);
        Assert.DoesNotContain(ZigZag.Detect(closed, 10, lastBarConfirms: false), swing => swing.Kind == SwingKind.High && !swing.IsDeveloping);
    }

    [Fact]
    public void Count_slot_selects_without_rescan()
    {
        var cache = new AnalysisCache();
        cache.OnBarClose(Path(24), new AnalysisRequest(3, 0.4, 50, 5, 1), "TEST", "1m");
        int calls = cache.AnalyzeCalls;
        Pattern? primary = cache.Scene(CountSlot.Primary, SceneOptions.LabelsOnly).Labels.Count >= 0
            ? cache.Counts.Primary
            : null;
        _ = cache.Scene(CountSlot.Alternate, new SceneOptions(false, false, true));
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Equal(primary, cache.Counts.Primary);
    }

    [Fact]
    public void Evidence_toggle_does_not_rescan()
    {
        var cache = new AnalysisCache();
        cache.OnBarClose(Path(24), new AnalysisRequest(3, 0.4, 50, 5, 1), "TEST", "1m");
        int calls = cache.AnalyzeCalls;
        ChartScene plain = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, false, ShowInvalidation: false, ShowTargets: false));
        ChartScene evidence = cache.Scene(
            CountSlot.Primary,
            new SceneOptions(true, true, true, true, true, new HashSet<string> { "Minuette" }));
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Equal(cache.Counts.Primary, cache.Counts.Choose(CountSlot.Primary));
        Assert.True(plain.Lines.Count != evidence.Lines.Count || plain.Labels.Count != evidence.Labels.Count || plain.Reasoning != evidence.Reasoning);
        ChartScene context = cache.Scene(CountSlot.Primary, new SceneOptions(false, false, false, ShowInvalidation: false, ShowTargets: false, ShowContext: true));
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Equal(cache.Counts.Primary, cache.Counts.Choose(CountSlot.Primary));
        Assert.True(context.Labels.Count >= plain.Labels.Count);
        ChartScene topChannels = cache.Scene(CountSlot.Primary, new SceneOptions(false, true, false, ShowInvalidation: false, ShowTargets: false, ChannelDegree: ChannelDegree.Top));
        ChartScene allChannels = cache.Scene(CountSlot.Primary, new SceneOptions(false, true, false, ShowInvalidation: false, ShowTargets: false, ChannelDegree: ChannelDegree.AllVisible));
        Assert.Equal(calls, cache.AnalyzeCalls);
        Assert.Equal(cache.Counts.Primary, cache.Counts.Choose(CountSlot.Primary));
        Assert.True(topChannels.Lines.Count(line => line.Kind == StrokeKind.Channel) <= allChannels.Lines.Count(line => line.Kind == StrokeKind.Channel));

        string analysis = AnalysisSignature.Build(14, 1.5, 400, 5, Degree.Minute, 3, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 100);
        Assert.False(AnalysisSignature.Changed(analysis, AnalysisSignature.Build(14, 1.5, 400, 5, Degree.Minute, 3, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 100)));
        Assert.True(AnalysisSignature.Changed(analysis, AnalysisSignature.Build(15, 1.5, 400, 5, Degree.Minute, 3, ChartPreset.Intraday, WindowMode.LastNBars, "09:30", "16:00", "America/New_York", 0.01, 100)));
        string indicator = File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
        Assert.Contains("AnalysisSignature.Changed", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("dirty", indicator, StringComparison.Ordinal);
        Assert.Contains("HoverEvidence", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("HoverEvidence", analysis, StringComparison.Ordinal);
        int signature = indicator.IndexOf("AnalysisSignature.Build", StringComparison.Ordinal);
        int display = indicator.IndexOf("string display =", StringComparison.Ordinal);
        Assert.True(signature >= 0 && display > signature);
        Assert.DoesNotContain("HoverEvidence", indicator[signature..display], StringComparison.Ordinal);
        Assert.DoesNotContain("LabelPlate", indicator[signature..display], StringComparison.Ordinal);
        Assert.DoesNotContain("LabelText", indicator[signature..display], StringComparison.Ordinal);
        Assert.DoesNotContain("ShowReading", indicator[signature..display], StringComparison.Ordinal);
        Assert.Contains("LabelPlate", indicator[display..], StringComparison.Ordinal);
        Assert.Contains("LabelText", indicator[display..], StringComparison.Ordinal);
        Assert.Contains("ShowReading", indicator[display..], StringComparison.Ordinal);
    }

    [Fact]
    public void Preset_sets_anchor_depth_and_visible_degrees()
    {
        Assert.Equal(Degree.Minute, ChartPresets.Anchor(ChartPreset.Intraday));
        Assert.Equal(3, ChartPresets.Depth(ChartPreset.Intraday));
        Assert.Equal("Subminuette, Minuette, Minute", ChartPresets.Visible(ChartPreset.Intraday));
        Assert.Equal("Minor", ChartPresets.Anchor(ChartPreset.Swing));
        Assert.Equal(ChartPreset.Custom, ChartPresets.Resolve(ChartPreset.Intraday, "Minor", 3));
        Assert.Equal(ChartPreset.Custom, ChartPresets.Resolve(ChartPreset.Intraday, Degree.Minute, 2));
        Assert.Equal(ChartPreset.Intraday, ChartPresets.Resolve(ChartPreset.Intraday, Degree.Minute, 3));
    }

    private static Bar[] Bars(params double[] prices) =>
        prices.Select((price, index) => Bar.Point(index, price)).ToArray();

    private static Swing[] Swings(params double[] prices) =>
        prices.Select((price, index) => new Swing(
            index,
            index,
            DateTime.UnixEpoch.AddMinutes(index),
            price,
            index % 2 == 0 ? SwingKind.Low : SwingKind.High,
            false)).ToArray();

    private static Bar[] Path(int count)
    {
        var bars = new Bar[count];
        double price = 100;
        for (int i = 0; i < count; i++)
        {
            double next = price + ((i % 4) - 1.5) * 4;
            bars[i] = new Bar(i, DateTime.UnixEpoch.AddMinutes(i), price, Math.Max(price, next) + 0.4, Math.Min(price, next) - 0.4, next, 1);
            price = next;
        }

        return bars;
    }
}
