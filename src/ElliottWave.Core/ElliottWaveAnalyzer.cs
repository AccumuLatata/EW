namespace ElliottWave;

public sealed record AnalysisRequest(
    int AtrLength,
    double AtrMultiple,
    int WindowBars,
    int MaxSwingStep,
    int Depth = Degree.DefaultDepth,
    string AnchorDegree = Degree.Minute,
    double TickSize = 0.01,
    bool LastBarForming = false,
    DateTime? PinnedOriginUtc = null,
    IReadOnlyList<DateTime>? ForcedPivotUtc = null,
    BiasMode Bias = BiasMode.Off,
    IReadOnlyList<Bar>? HigherTimeframeBars = null,
    AnalysisProfile Profile = AnalysisProfile.Orthodox,
    bool StrictS1 = false,
    bool StrictS2 = false,
    bool StrictS3 = false,
    bool StrictS4 = false,
    bool StrictS5 = false,
    DateTime? DeepenOriginUtc = null,
    DateTime? DeepenEndUtc = null,
    CountSlot DeepenSlot = CountSlot.Primary,
    PatternFamily? DeepenFamily = null,
    bool LogScale = false,
    bool AnalystMode = false,
    PatternFamily AnalystFamily = PatternFamily.Impulse,
    IReadOnlyList<ManualPivot>? AnalystPivots = null,
    DateTime? SpanStartUtc = null,
    DateTime? SpanEndUtc = null)
{
    public const int MinSwingStep = 1;
    public const int MaxSwingStepLimit = 11;

    public static AnalysisRequest Default { get; } = new(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep);

    public AnalysisRequest()
        : this(14, 1.5, 400, ImpulseScanner.DefaultMaxSwingStep)
    {
    }

    public int ClampedSwingStep => Math.Clamp(MaxSwingStep, MinSwingStep, MaxSwingStepLimit);

    public int ClampedDepth => Math.Clamp(Depth, 1, Degree.MaxDepth);
}

public readonly record struct AnalysisRun(
    CountSet Counts,
    IReadOnlyList<Swing> Swings,
    IReadOnlyList<Swing>? MajorSwings = null,
    double LastAtr = 0,
    IReadOnlyList<IReadOnlyList<Swing>>? Scales = null);

public static class ElliottWaveAnalyzer
{
    public const double MajorSwingMultiple = 2.5;
    public const double ScaleMultiple = 2.5;
    public const int MinSwingsForScale = 6;
    public const string MajorSwingCapNotice = "Major swing cap was hit.";

    public static string ScaleCapNotice(int scale) =>
        scale == 0 ? NestedSearch.SwingCapNotice : $"Swing scale {scale} cap was hit.";

    public static CountSet Analyze(IReadOnlyList<Bar> bars, AnalysisRequest? request = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        request ??= AnalysisRequest.Default;
        if (bars.Count == 0)
            return CountSet.Empty;

        return Run(bars, request, allowShallowFallback: true).Counts;
    }

    public static AnalysisRun Run(IReadOnlyList<Bar> bars, AnalysisRequest? request = null) =>
        Run(bars, request, allowShallowFallback: true);

    private static AnalysisRun Run(IReadOnlyList<Bar> bars, AnalysisRequest? request, bool allowShallowFallback)
    {
        ArgumentNullException.ThrowIfNull(bars);
        request ??= AnalysisRequest.Default;
        if (bars.Count == 0)
            return new AnalysisRun(CountSet.Empty, [], LastAtr: 0);

        using (MeasureScale.Use(request.LogScale))
            return RunMeasured(bars, request, allowShallowFallback);
    }

    private static AnalysisRun RunMeasured(IReadOnlyList<Bar> bars, AnalysisRequest request, bool allowShallowFallback)
    {
        // ATR and the zigzag see every bar. The window only drops hypotheses that ended before it.
        bool spanSelected = request.SpanStartUtc is not null || request.SpanEndUtc is not null;
        IReadOnlyList<Bar> fullBars = bars;
        int spanEnd = SpanEndIndex(fullBars, request.SpanEndUtc);
        if (spanSelected)
            bars = fullBars.Take(spanEnd + 1).ToArray();
        IReadOnlyList<Swing> detected = ZigZag.Detect(
            bars,
            Atr.Reversal(fullBars, request.AtrLength, request.AtrMultiple),
            lastBarConfirms: !request.LastBarForming);
        IReadOnlyList<Swing> swings = ForcedPivots.Apply(bars, detected, request.ForcedPivotUtc, out string? forcedNotice);
        int windowStart = bars.Count <= request.WindowBars
            ? bars[0].Index
            : bars[bars.Count - request.WindowBars].Index;
        int spanStart = SpanStartIndex(fullBars, request.SpanStartUtc, windowStart);
        if (spanSelected)
            swings = swings.Where(swing => swing.BarIndex >= spanStart && swing.BarIndex <= bars[^1].Index).ToArray();
        Swing? pinnedSwing = ResolvePin(bars, swings, request.PinnedOriginUtc, out string? pinNotice);
        IReadOnlyList<Swing> kept = RetainRecent(swings);
        bool capped = swings.Count > ImpulseScanner.DefaultMaxSwings;
        var scales = new List<IReadOnlyList<Swing>> { kept };
        var scaleCapped = new List<bool> { capped };
        IReadOnlyList<Swing> major = [];
        HashSet<int>? majorBars = null;
        if (request.ClampedDepth > 1)
        {
            double multiple = request.AtrMultiple;
            for (int scale = 1; scale < 8; scale++)
            {
                multiple *= ScaleMultiple;
                IReadOnlyList<Swing> detectedScale = ZigZag.Detect(
                    bars,
                    Atr.Reversal(fullBars, request.AtrLength, multiple),
                    lastBarConfirms: !request.LastBarForming);
                if (spanSelected)
                    detectedScale = detectedScale.Where(swing => swing.BarIndex >= spanStart && swing.BarIndex <= bars[^1].Index).ToArray();
                if (detectedScale.Count < MinSwingsForScale)
                    break;
                bool truncated = detectedScale.Count > ImpulseScanner.DefaultMaxSwings;
                IReadOnlyList<Swing> keptScale = truncated
                    ? detectedScale.Skip(detectedScale.Count - ImpulseScanner.DefaultMaxSwings).ToArray()
                    : detectedScale;
                scales.Add(keptScale);
                scaleCapped.Add(truncated);
            }

            if (scales.Count > 1)
            {
                major = scales[1];
                majorBars = major.Select(swing => swing.BarIndex).ToHashSet();
            }
        }

        bool pinOutsideCap = PinOutsideCap(kept, pinnedSwing, capped, request.ClampedDepth, scales);

        var scanned = ImpulseScanner.Find(bars, kept, request.ClampedSwingStep);
        scanned.AddRange(CorrectiveScanner.Find(bars, kept, request.ClampedSwingStep));
        scanned.AddRange(TriangleScanner.Find(kept, request.ClampedSwingStep, scanned));
        scanned.AddRange(DiagonalScanner.Find(kept, request.ClampedSwingStep));
        string anchor = Degree.Normalize(request.AnchorDegree);
        double[] atr = Atr.Wilder(fullBars, Math.Max(1, request.AtrLength));
        double lastAtr = atr.Length == 0 ? 0 : atr[Math.Min(spanEnd, atr.Length - 1)];
        int latestBar = bars[^1].Index;
        if (spanSelected)
            windowStart = spanStart;

        List<Pattern> accepted = BuildAtDepth(bars, kept, scanned, request, anchor, lastAtr, latestBar, windowStart, request.ClampedDepth, majorBars, major, scales, pinnedSwing);
        List<Pattern> contextPool = [.. accepted];
        foreach (Pattern pattern in scanned)
        {
            if (pattern.End.BarIndex >= windowStart)
                contextPool.Add(pattern);
        }

        contextPool = StrictProfile.Apply(contextPool, request);
        List<Pattern> found = KeepMajorEndpoints([.. accepted], anchor, majorBars, kept, scales);
        string? depthNotice = null;
        if (allowShallowFallback && request.ClampedDepth > 1 && found.Count == 0)
        {
            List<Pattern> shallow = BuildAtDepth(bars, kept, scanned, request, anchor, lastAtr, latestBar, windowStart, 1, null, [], [kept]);
            if (shallow.Count > 0)
            {
                found = shallow;
                contextPool = shallow;
                depthNotice = "Nested waves were not found. Showing the depth 1 count.";
            }
        }

        if (request.PinnedOriginUtc is not null && pinnedSwing is null)
            found.Clear();

        // Pinning keeps counts that start at the pin. A context wave ends at that origin and starts earlier,
        // so context is chosen from the pool built before this filter.
        if (pinnedSwing is Swing pin)
        {
            List<Pattern> atPin = found.Where(pattern => pattern.Origin.TimeUtc == pin.TimeUtc).ToList();
            if (allowShallowFallback && atPin.Count == 0 && request.ClampedDepth > 1 && !pinOutsideCap)
            {
                List<Pattern> shallow = BuildAtDepth(bars, kept, scanned, request, anchor, lastAtr, latestBar, windowStart, 1, null, [], [kept]);
                List<Pattern> shallowAtPin = shallow
                    .Where(pattern => pattern.Origin.TimeUtc == pin.TimeUtc)
                    .ToList();
                if (shallowAtPin.Count > 0)
                {
                    contextPool = shallow;
                    found = shallowAtPin;
                    depthNotice = Join(depthNotice, "No nested count starts at the pinned origin. Showing the depth 1 count.");
                }
                else
                {
                    found = atPin;
                }
            }
            else
            {
                found = atPin;
            }
        }

        int latestSwing = swings.Count == 0 ? -1 : swings[^1].BarIndex;
        double latestPrice = swings.Count == 0 ? double.NaN : swings[^1].Price;
        if (request.PinnedOriginUtc is not null && found.Count == 0)
        {
            string reason = pinOutsideCap
                ? "Pinned origin is outside the last 64 swings."
                : "Pinned origin admits no valid count.";
            return new AnalysisRun(new CountSet(null, null, reason), swings, major, lastAtr);
        }

        Pattern? higher = HigherPrimary(request);
        CountSet chosen = PatternRank.Choose(
            found,
            bars[^1].Close,
            latestSwing,
            latestPrice,
            request.Bias,
            higher);
        string? notice = null;
        for (int scale = 0; scale < scaleCapped.Count; scale++)
        {
            if (scaleCapped[scale])
                notice = Join(notice, ScaleCapNotice(scale));
        }
        if (depthNotice is not null)
            notice = Join(notice, depthNotice);
        if (pinNotice is not null)
            notice = Join(notice, pinNotice);
        if (pinnedSwing is Swing pinnedAt)
            notice = Join(notice, "Origin pinned at " + pinnedAt.TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture) + ".");
        if (chosen.Primary is Pattern primary && latestSwing >= 0 && primary.End.BarIndex != latestSwing)
            notice = Join(notice, "The count ends before the latest swing.");
        if (chosen.Primary is Pattern built && !string.Equals(DegreeMeasure.Of(built), anchor, StringComparison.Ordinal))
            notice = Join(notice, "Measured degree " + DegreeMeasure.Of(built) + ". Requested anchor " + anchor + ".");
        if (request.Bias != BiasMode.Off)
            notice = Join(notice, BiasSentence(request.Bias, higher));
        if (!string.IsNullOrEmpty(forcedNotice))
            notice = Join(notice, forcedNotice);
        if (spanSelected)
        {
            Bar spanStartBar = fullBars.First(bar => bar.Index == spanStart);
            string spanNotice = "Span " + spanStartBar.TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture)
                + " to " + bars[^1].TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture) + ".";
            notice = Join(notice, spanNotice);
        }
        if (notice is not null)
            chosen = chosen with { Notice = notice };
        if (chosen.Primary is Pattern selected)
        {
            IReadOnlyList<Pattern> chain = ContextChain(contextPool, selected, request.TickSize, latestBar);
            chosen = chosen with
            {
                ContextChain = chain,
                Context = chain.Count == 0 ? null : chain[^1],
            };
        }
        if (chosen.Primary is Pattern measuredPrimary)
            chosen = chosen with { Primary = DegreeMeasure.Assign(measuredPrimary) };
        if (chosen.Alternate is Pattern measuredAlternate)
            chosen = chosen with { Alternate = DegreeMeasure.Assign(measuredAlternate) };
        if (chosen.ContextChain is IReadOnlyList<Pattern> measuredChain && measuredChain.Count > 0)
        {
            Pattern[] assigned = measuredChain.Select(DegreeMeasure.Assign).ToArray();
            chosen = chosen with { ContextChain = assigned, Context = assigned[^1] };
        }
        found = found.Select(DegreeMeasure.Assign).ToList();
        chosen = PatternRank.AttachLattice(chosen, found, bars[^1].Close, latestSwing, latestPrice);
        if (request.DeepenOriginUtc is DateTime deepenOrigin && request.DeepenEndUtc is DateTime deepenEnd)
        {
            Pattern? before = request.DeepenSlot == CountSlot.Alternate ? chosen.Alternate : chosen.Primary;
            if (request.DeepenSlot == CountSlot.Alternate)
            {
                if (chosen.Alternate is Pattern alternateToDeepen)
                    chosen = chosen with { Alternate = DeepenWave(bars, kept, alternateToDeepen, deepenOrigin, deepenEnd, request, lastAtr, latestBar) };
            }
            else if (chosen.Primary is Pattern primaryToDeepen)
            {
                chosen = chosen with { Primary = DeepenWave(bars, kept, primaryToDeepen, deepenOrigin, deepenEnd, request, lastAtr, latestBar) };
            }

            Pattern? after = request.DeepenSlot == CountSlot.Alternate ? chosen.Alternate : chosen.Primary;
            if (before is Pattern previous && after is Pattern deepened)
            {
                found = found
                    .Select(pattern => SameLatticePattern(pattern, previous) ? deepened : pattern)
                    .ToList();
            }

            chosen = PatternRank.AttachLattice(chosen, found, bars[^1].Close, latestSwing, latestPrice);
        }
        chosen = SpanAlternatives.Attach(chosen, bars, kept, found, request.ClampedSwingStep);
        if (request.AnalystMode)
            chosen = ApplyManual(chosen, bars, request);
        return new AnalysisRun(chosen, swings, major, lastAtr, scales);
    }

    private static CountSet ApplyManual(CountSet chosen, IReadOnlyList<Bar> bars, AnalysisRequest request)
    {
        IReadOnlyList<ManualPivot> pivots = request.AnalystPivots ?? [];
        if (pivots.Count == 0)
            return chosen;

        ManualCheck check = ManualCount.Check(bars, request.AnalystFamily, pivots);
        if (!check.Passed)
        {
            string notice = "Manual count check failed: " + check.FailedRule + ".";
            return chosen with
            {
                Notice = string.IsNullOrEmpty(chosen.Notice) ? notice : chosen.Notice + " " + notice,
                Manual = check,
            };
        }

        Pattern drawn = DegreeMeasure.Assign(check.Count!);
        CountSet basis = chosen;
        if (request.PinnedOriginUtc is null)
        {
            CountSet pinned = Analyze(
                bars,
                request with
                {
                    AnalystMode = false,
                    AnalystPivots = null,
                    PinnedOriginUtc = drawn.Origin.TimeUtc,
                });
            basis = pinned.Primary is null
                ? chosen with { Notice = string.IsNullOrEmpty(pinned.Notice) ? chosen.Notice : Join(chosen.Notice, pinned.Notice) }
                : pinned;
        }

        string passed = "Manual count check passed. Origin " + drawn.Origin.TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture) + ".";
        return basis with
        {
            Primary = drawn,
            Notice = Join(basis.Notice, passed),
            Manual = check with { Count = drawn },
        };
    }

    private static bool SameLatticePattern(Pattern left, Pattern right) =>
        left.Family == right.Family
        && left.Origin.BarIndex == right.Origin.BarIndex
        && left.End.BarIndex == right.End.BarIndex
        && left.SamePivots(right);

    private static List<Pattern> BuildAtDepth(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> kept,
        List<Pattern> scanned,
        AnalysisRequest request,
        string anchor,
        double lastAtr,
        int latestBar,
        int windowStart,
        int depth,
        HashSet<int>? majorBars,
        IReadOnlyList<Swing> major,
        IReadOnlyList<IReadOnlyList<Swing>> scales,
        Swing? pinnedSwing = null)
    {
        List<Pattern> found = NestedSearch.Complete(bars, kept, scanned, depth, anchor, majorBars);
        bool majorOutsideMinor = major.Any(swing => kept.All(minorSwing => minorSwing.BarIndex != swing.BarIndex));
        if (depth > 1 && major.Count >= 2 && (found.Count == 0 || majorOutsideMinor))
        {
            List<Pattern> majorFound = MajorNested(bars, kept, scanned, major, request, anchor, depth, majorBars);
            if (found.Count == 0)
                found = majorFound;
            else
                found.AddRange(majorFound);
        }

        if (depth > 1 && kept.Count > 0)
        {
            int oldestMinor = kept[0].BarIndex;
            for (int scale = 2; scale < scales.Count; scale++)
            {
                IReadOnlyList<Swing> coarse = scales[scale];
                if (coarse.Count < 2 || coarse.All(swing => swing.BarIndex >= oldestMinor))
                    continue;
                IReadOnlyList<Swing> recovery = pinnedSwing is Swing pin && pin.BarIndex < oldestMinor
                    ? coarse
                    : RecoverySwings(coarse, oldestMinor);
                if (recovery.Count < 2)
                    continue;
                var coarseScanned = ImpulseScanner.Find(bars, recovery, request.ClampedSwingStep);
                coarseScanned.AddRange(CorrectiveScanner.Find(bars, recovery, request.ClampedSwingStep));
                coarseScanned.AddRange(TriangleScanner.Find(recovery, request.ClampedSwingStep, coarseScanned));
                coarseScanned.AddRange(DiagonalScanner.Find(recovery, request.ClampedSwingStep));
                string recoveryDegree = Degree.Child(anchor);
                foreach (Pattern pattern in coarseScanned)
                {
                    if (pattern.End.BarIndex >= windowStart
                        && (pattern.Origin.BarIndex < oldestMinor || pattern.End.BarIndex < oldestMinor))
                        found.Add(WithDegree(pattern, recoveryDegree));
                }
            }
        }
        found = GuidelinePass.Apply(found, request.TickSize, lastAtr);
        List<Pattern> childPool = Flatten(found);
        childPool.AddRange(scanned);
        IReadOnlyList<Swing> phaseSwings = majorBars is null ? kept : major;
        List<Pattern> phases = PhaseBuilder.Build(bars, phaseSwings, anchor, latestBar, depth, childPool);
        for (int i = 0; i < phases.Count; i++)
            phases[i] = PhaseScore.Apply(phases[i], bars);
        phases = GuidelinePass.Apply(phases, request.TickSize, lastAtr);
        found.AddRange(phases);
        for (int i = 0; i < found.Count; i++)
            found[i] = LiveRules.Apply(found[i], request.TickSize, latestBar);
        found.RemoveAll(pattern => pattern.End.BarIndex < windowStart);
        if (request.SpanStartUtc is not null || request.SpanEndUtc is not null)
            found.RemoveAll(pattern => pattern.End.BarIndex > latestBar || pattern.Origin.BarIndex < windowStart);
        return StrictProfile.Apply(found, request);
    }

    private static List<Pattern> KeepMajorEndpoints(
        List<Pattern> found,
        string anchor,
        HashSet<int>? majorBars,
        IReadOnlyList<Swing> kept,
        IReadOnlyList<IReadOnlyList<Swing>> scales)
    {
        if (majorBars is null)
            return found;

        HashSet<int> endpointBars = [.. majorBars];
        if (kept.Count > 0)
        {
            int oldestMinor = kept[0].BarIndex;
            for (int scale = 2; scale < scales.Count; scale++)
            {
                foreach (Swing swing in scales[scale])
                {
                    if (swing.BarIndex < oldestMinor)
                        endpointBars.Add(swing.BarIndex);
                }
            }
        }

        found.RemoveAll(pattern =>
            pattern.Degree == anchor && !NestedSearch.TopEndpointsAreMajor(pattern, endpointBars));
        return found;
    }

    private static List<Pattern> MajorNested(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> kept,
        List<Pattern> minorScanned,
        IReadOnlyList<Swing> major,
        AnalysisRequest request,
        string anchor,
        int depth,
        HashSet<int>? majorBars,
        List<Pattern>? minorChildren = null)
    {
        var scanned = ImpulseScanner.Find(bars, major, request.ClampedSwingStep);
        scanned.AddRange(CorrectiveScanner.Find(bars, major, request.ClampedSwingStep));
        scanned.AddRange(TriangleScanner.Find(major, request.ClampedSwingStep, scanned));
        scanned.AddRange(DiagonalScanner.Find(major, request.ClampedSwingStep));
        List<Pattern> found = NestedSearch.Complete(bars, major, scanned, depth, anchor, majorBars);
        minorChildren ??= NestedSearch.Complete(bars, kept, minorScanned, Math.Max(1, depth - 1), Degree.Child(anchor));
        for (int i = 0; i < found.Count; i++)
            found[i] = Subdivide(found[i], minorChildren);
        return found;
    }

    private static Pattern Subdivide(Pattern pattern, List<Pattern> minorChildren)
    {
        if (pattern.Children.Count == 0)
            return pattern;

        Pattern[] children = pattern.Children.Select(child =>
        {
            Pattern? minor = minorChildren.FirstOrDefault(candidate =>
                candidate.Family == child.Family
                && candidate.Origin.BarIndex == child.Origin.BarIndex
                && candidate.End.BarIndex == child.End.BarIndex);
            return minor ?? Subdivide(child, minorChildren);
        }).ToArray();
        return pattern with { Children = children };
    }

    private static Pattern DeepenWave(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> kept,
        Pattern count,
        DateTime originUtc,
        DateTime endUtc,
        AnalysisRequest request,
        double lastAtr,
        int latestBar)
    {
        Pattern? parent = FindSpan(count, originUtc, endUtc, request.DeepenFamily);
        if (parent is null)
            return count;

        Pattern deepened = DeepenParent(bars, kept, parent, request, lastAtr, latestBar);
        if (ReferenceEquals(deepened, parent)
            || (SamePivots(deepened, parent) && SubtreeDepth(deepened) <= SubtreeDepth(parent)))
            return count;

        Pattern replaced = ReplaceSpan(count, parent, deepened);
        if (ReferenceEquals(replaced, count))
            return count;
        if (parent.Origin.TimeUtc == count.Origin.TimeUtc
            && parent.End.TimeUtc == count.End.TimeUtc
            && parent.Family == count.Family)
            return replaced;

        Pattern? rescored = RescoreDeepened(replaced, request, lastAtr, latestBar);
        if (rescored is not Pattern accepted || accepted.Family != count.Family || !SamePivotBars(accepted, count))
            return count;

        return DegreeMeasure.Assign(accepted);
    }

    private static Pattern DeepenParent(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> kept,
        Pattern parent,
        AnalysisRequest request,
        double lastAtr,
        int latestBar)
    {
        int deeper = Math.Min(Degree.MaxDepth, SubtreeDepth(parent) + 1);
        if (deeper <= SubtreeDepth(parent))
            return parent;

        Swing[] span = SpanSwings(kept, parent);
        if (span.Length >= 2)
        {
            var scanned = ImpulseScanner.Find(bars, span, request.ClampedSwingStep);
            scanned.AddRange(CorrectiveScanner.Find(bars, span, request.ClampedSwingStep));
            scanned.AddRange(TriangleScanner.Find(span, request.ClampedSwingStep, scanned));
            scanned.AddRange(DiagonalScanner.Find(span, request.ClampedSwingStep));
            List<Pattern> rebuilt = GuidelinePass.Apply(
                NestedSearch.Complete(bars, span, scanned, deeper, parent.Degree),
                request.TickSize,
                lastAtr);
            Pattern? match = rebuilt
                .Where(pattern =>
                    pattern.Family == parent.Family
                    && SamePivotBars(pattern, parent)
                    && SubtreeDepth(pattern) > SubtreeDepth(parent))
                .OrderByDescending(PatternRank.RankingScore)
                .ThenBy(pattern => pattern.Origin.BarIndex)
                .ThenBy(pattern => PatternRank.FamilyOrder(pattern.Family))
                .FirstOrDefault();
            if (match is not null)
            {
                Pattern? rescored = RescoreDeepened(parent with { Children = match.Children }, request, lastAtr, latestBar);
                if (rescored is Pattern accepted && accepted.Family == parent.Family && SamePivotBars(accepted, parent))
                    return DegreeMeasure.Assign(accepted);
                return parent;
            }
        }

        if (parent.Children.Count == 0)
            return parent;

        Pattern[] children = parent.Children
            .Select(child => DeepenParent(bars, kept, child, request, lastAtr, latestBar))
            .ToArray();
        if (children.SequenceEqual(parent.Children))
            return parent;
        Pattern? rescoredChildren = RescoreDeepened(parent with { Children = children }, request, lastAtr, latestBar);
        return rescoredChildren is Pattern acceptedChildren
            ? DegreeMeasure.Assign(acceptedChildren)
            : parent;
    }

    private static Pattern? RescoreDeepened(Pattern pattern, AnalysisRequest request, double lastAtr, int latestBar)
    {
        Pattern scored = GuidelinePass.Apply(
            [GuidelinePass.WithoutPassDecorations(pattern)],
            request.TickSize,
            lastAtr)[0];
        scored = LiveRules.Apply(scored, request.TickSize, latestBar);
        List<Pattern> kept = StrictProfile.Apply([scored], request);
        return kept.Count == 0 ? null : kept[0];
    }

    private static Swing[] SpanSwings(IReadOnlyList<Swing> swings, Pattern parent)
    {
        var span = swings
            .Where(swing => swing.BarIndex >= parent.Origin.BarIndex && swing.BarIndex <= parent.End.BarIndex)
            .ToList();
        foreach (Swing pivot in parent.Pivots)
        {
            if (span.All(swing => swing.BarIndex != pivot.BarIndex))
                span.Add(pivot);
        }

        return span.OrderBy(swing => swing.BarIndex).ToArray();
    }

    private static bool SamePivotBars(Pattern left, Pattern right) =>
        left.Pivots.Select(pivot => pivot.BarIndex).SequenceEqual(right.Pivots.Select(pivot => pivot.BarIndex));

    private static bool SamePivots(Pattern left, Pattern right) => SamePivotBars(left, right);

    private static Pattern? FindSpan(Pattern pattern, DateTime originUtc, DateTime endUtc, PatternFamily? family)
    {
        if (pattern.Origin.TimeUtc == originUtc
            && pattern.End.TimeUtc == endUtc
            && (family is null || pattern.Family == family))
            return pattern;
        foreach (Pattern child in pattern.Children)
        {
            Pattern? found = FindSpan(child, originUtc, endUtc, family);
            if (found is not null)
                return found;
        }

        return family is PatternFamily wanted
            ? FindExtended(pattern, originUtc, endUtc, wanted)
            : null;
    }

    private static Pattern? FindExtended(Pattern pattern, DateTime originUtc, DateTime endUtc, PatternFamily family)
    {
        Pattern? best = null;
        CollectExtended(pattern, originUtc, endUtc, family, ref best);
        return best;
    }

    private static void CollectExtended(
        Pattern pattern,
        DateTime originUtc,
        DateTime endUtc,
        PatternFamily family,
        ref Pattern? best)
    {
        if (pattern.Origin.TimeUtc == originUtc
            && pattern.Family == family
            && pattern.End.TimeUtc >= endUtc
            && (best is null || pattern.End.TimeUtc < best.End.TimeUtc))
            best = pattern;
        foreach (Pattern child in pattern.Children)
            CollectExtended(child, originUtc, endUtc, family, ref best);
    }

    private static int SubtreeDepth(Pattern pattern)
    {
        int deepest = 1;
        foreach (Pattern child in pattern.Children)
            deepest = Math.Max(deepest, 1 + SubtreeDepth(child));
        return deepest;
    }

    private static Pattern ReplaceSpan(Pattern pattern, Pattern parent, Pattern deepened)
    {
        if (pattern.Origin.TimeUtc == parent.Origin.TimeUtc
            && pattern.End.TimeUtc == parent.End.TimeUtc
            && pattern.Family == parent.Family)
            return deepened with { Degree = pattern.Degree };

        if (pattern.Children.Count == 0)
            return pattern;

        Pattern[] children = pattern.Children.Select(child => ReplaceSpan(child, parent, deepened)).ToArray();
        return pattern with { Children = children };
    }

    private static IReadOnlyList<Pattern> ContextChain(IReadOnlyList<Pattern> found, Pattern primary, double tick, int latestBar)
    {
        var byEnd = new Dictionary<int, List<Pattern>>();
        foreach (Pattern pattern in found)
        {
            if (!byEnd.TryGetValue(pattern.End.BarIndex, out List<Pattern>? bucket))
            {
                bucket = [];
                byEnd[pattern.End.BarIndex] = bucket;
            }

            bucket.Add(pattern);
        }

        string measured = DegreeMeasure.Of(primary);
        string? higher = HigherDegree(measured);
        var degrees = new Dictionary<Pattern, string>();
        var chain = new List<Pattern>();
        Pattern next = primary;
        for (int step = 0; step < found.Count; step++)
        {
            Pattern? prior = ContextBefore(byEnd, next, measured, higher, degrees, tick, latestBar);
            if (prior is null || prior.Origin.BarIndex >= next.Origin.BarIndex)
                break;
            if (chain.Any(pattern => pattern.Origin.BarIndex == prior.Origin.BarIndex && pattern.End.BarIndex == prior.End.BarIndex && pattern.Family == prior.Family))
                break;
            chain.Add(prior);
            next = prior;
        }

        chain.Reverse();
        return chain;
    }

    private static Pattern? ContextBefore(
        Dictionary<int, List<Pattern>> byEnd,
        Pattern next,
        string measured,
        string? higher,
        Dictionary<Pattern, string> degrees,
        double tick,
        int latestBar)
    {
        if (!byEnd.TryGetValue(next.Origin.BarIndex, out List<Pattern>? bucket))
            return null;

        Pattern? best = null;
        foreach (Pattern candidate in bucket)
        {
            Pattern pattern = candidate.Phase == PatternPhase.Complete
                ? candidate
                : LiveRules.Apply(candidate, tick, latestBar);
            if (pattern.Phase != PatternPhase.Complete)
                continue;
            if (!degrees.TryGetValue(pattern, out string? degree))
            {
                degree = DegreeMeasure.Of(pattern);
                degrees[pattern] = degree;
            }

            if (degree != measured && degree != higher)
                continue;
            if (pattern.Rules.Any(rule => rule.Required && !rule.Passed))
                continue;
            if (!PatternRank.StructurallyDifferent(pattern, next))
                continue;
            if (best is null
                || pattern.NormalizedScore > best.NormalizedScore
                || (pattern.NormalizedScore == best.NormalizedScore && pattern.Origin.BarIndex < best.Origin.BarIndex)
                || (pattern.NormalizedScore == best.NormalizedScore && pattern.Origin.BarIndex == best.Origin.BarIndex && PatternRank.FamilyOrder(pattern.Family) < PatternRank.FamilyOrder(best.Family)))
                best = pattern;
        }

        return best;
    }

    private static string? HigherDegree(string degree)
    {
        int index = Array.IndexOf(Degree.SmallestToLargest, degree);
        if (index < 0 || index + 1 >= Degree.SmallestToLargest.Length)
            return null;
        return Degree.SmallestToLargest[index + 1];
    }

    private static Swing? ResolvePin(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        DateTime? pinned,
        out string? notice)
    {
        notice = null;
        if (pinned is not DateTime time || swings.Count == 0)
            return null;

        foreach (Swing swing in swings)
        {
            if (swing.TimeUtc == time)
                return swing;
        }

        Bar? bar = null;
        foreach (Bar candidate in bars)
        {
            if (candidate.TimeUtc == time)
            {
                bar = candidate;
                break;
            }
        }

        if (bar is not Bar clicked)
            return null;

        Swing nearest = swings[0];
        int best = Math.Abs(nearest.BarIndex - clicked.Index);
        foreach (Swing swing in swings)
        {
            int gap = Math.Abs(swing.BarIndex - clicked.Index);
            if (gap < best)
            {
                best = gap;
                nearest = swing;
            }
        }

        notice = "Pinned origin moved to the swing at " + nearest.TimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture) + ".";
        return nearest;
    }

    private static IReadOnlyList<Swing> RecoverySwings(IReadOnlyList<Swing> coarse, int oldestMinor)
    {
        int lastOlder = -1;
        for (int i = 0; i < coarse.Count; i++)
        {
            if (coarse[i].BarIndex < oldestMinor)
                lastOlder = i;
        }

        if (lastOlder < 0)
            return [];
        int end = Math.Min(coarse.Count, lastOlder + 1 + ImpulseScanner.DefaultMaxSwingStep);
        var recovery = new Swing[end];
        for (int i = 0; i < end; i++)
            recovery[i] = coarse[i];
        return recovery;
    }

    private static Pattern WithDegree(Pattern pattern, string degree)
    {
        IReadOnlyList<Pattern> children = pattern.Children.Count == 0
            ? pattern.Children
            : pattern.Children.Select(child => WithDegree(child, Degree.Child(degree))).ToArray();
        return pattern with { Degree = degree, Children = children };
    }

    private static bool PinOutsideCap(
        IReadOnlyList<Swing> kept,
        Swing? pinned,
        bool capped,
        int depth,
        IReadOnlyList<IReadOnlyList<Swing>> scales)
    {
        if (!capped || pinned is not Swing pin || kept.Count == 0 || pin.BarIndex >= kept[0].BarIndex)
            return false;
        if (depth <= 1)
            return true;
        for (int scale = 1; scale < scales.Count; scale++)
        {
            if (scales[scale].Any(swing => swing.BarIndex == pin.BarIndex || swing.TimeUtc == pin.TimeUtc))
                return false;
        }

        return true;
    }

    private static List<Pattern> Flatten(IReadOnlyList<Pattern> patterns)
    {
        var all = new List<Pattern>();
        foreach (Pattern pattern in patterns)
            Walk(pattern, all);
        return all;
    }

    private static void Walk(Pattern pattern, List<Pattern> all)
    {
        all.Add(pattern);
        foreach (Pattern child in pattern.Children)
            Walk(child, all);
    }

    private static Pattern? HigherPrimary(AnalysisRequest request)
    {
        if (request.Bias == BiasMode.Off || request.HigherTimeframeBars is null)
            return null;
        IReadOnlyList<Bar> closed = Trend.WithoutFormingBar(request.HigherTimeframeBars);
        if (closed.Count == 0)
            return null;
        var higher = request with
        {
            Depth = 2,
            Bias = BiasMode.Off,
            HigherTimeframeBars = null,
            WindowBars = Math.Max(closed.Count, 1),
            LastBarForming = false,
            PinnedOriginUtc = null,
            ForcedPivotUtc = null,
            DeepenOriginUtc = null,
            DeepenEndUtc = null,
            DeepenFamily = null,
        };
        return Run(closed, higher, allowShallowFallback: false).Counts.Primary;
    }

    private static string BiasSentence(BiasMode bias, Pattern? higher)
    {
        string family = higher is null ? "missing" : higher.Family.ToString();
        return $"Bias {bias}, higher timeframe {family}, implied trend {Trend.Of(higher)}.";
    }

    private static int SpanEndIndex(IReadOnlyList<Bar> bars, DateTime? endUtc)
    {
        if (endUtc is not DateTime time)
            return bars.Count - 1;
        for (int i = 0; i < bars.Count; i++)
        {
            if (bars[i].TimeUtc == time)
                return i;
        }

        return bars.Count - 1;
    }

    private static int SpanStartIndex(IReadOnlyList<Bar> bars, DateTime? startUtc, int fallback)
    {
        if (startUtc is not DateTime time)
            return fallback;
        for (int i = 0; i < bars.Count; i++)
        {
            if (bars[i].TimeUtc == time)
                return bars[i].Index;
        }

        return fallback;
    }

    private static string Join(string? left, string right) =>
        string.IsNullOrEmpty(left) ? right : left + "\n" + right;

    /// <summary>
    /// Deepens one wave of a held count. The other waves stay as they are.
    /// The swing list is the full zigzag, so a held origin older than the proposal cap can still deepen.
    /// </summary>
    public static Pattern DeepenHeld(
        Pattern held,
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        AnalysisRequest request,
        double lastAtr)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(swings);
        ArgumentNullException.ThrowIfNull(request);
        if (request.DeepenOriginUtc is not DateTime origin || request.DeepenEndUtc is not DateTime end || bars.Count == 0)
            return held;

        Pattern deepened = DeepenWave(bars, swings, held, origin, end, request, lastAtr, bars[^1].Index);
        return deepened with { Degree = held.Degree };
    }

    public static IReadOnlyList<Swing> RetainRecent(IReadOnlyList<Swing> swings)
    {
        ArgumentNullException.ThrowIfNull(swings);
        return swings.Count <= ImpulseScanner.DefaultMaxSwings
            ? swings
            : swings.Skip(swings.Count - ImpulseScanner.DefaultMaxSwings).ToArray();
    }
}
