namespace ElliottWave;

public sealed record HeldUpdate(HeldCount Count, bool NeedsReview, string FailedRule);

/// <summary>
/// Applies later bars to a stored hold. Confirmed pivots stay. The open end may move or extend.
/// </summary>
public static class HeldCountUpdater
{
    public static HeldCount Update(HeldCount stored, IReadOnlyList<Bar> bars) =>
        Update(stored, bars, new AnalysisRequest(3, 0.05, 400, 5, 1, Degree.Minute)).Count;

    public static HeldUpdate Update(HeldCount stored, IReadOnlyList<Bar> bars, AnalysisRequest request)
    {
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(request);
        request = stored.HoldRequest(request);
        if (stored.Tree.Pivots.Count == 0)
            return new HeldUpdate(stored, false, "");
        if (bars.Count == 0 || MissingPivotBar(stored, bars))
            return new HeldUpdate(stored, true, "The pivot bar is missing.");

        // Stored pivots stay available even when proposal search keeps only the last 64 swings.
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, request.AtrLength, request.AtrMultiple));
        if (swings.Count == 0)
            return new HeldUpdate(stored, false, "");

        List<HeldPivot> pivots = [.. stored.Tree.Pivots];
        HeldPivot last = pivots[^1];
        int lastSwing = IndexOf(swings, last.TimeUtc);

        bool correctedLast = IsCorrected(stored, last.TimeUtc);
        if (lastSwing < 0)
        {
            if (correctedLast)
                return Finish(stored, pivots, bars, request);
            Swing? moved = MovedEnd(swings, pivots);
            if (moved is null)
                return new HeldUpdate(stored, false, "");
            pivots[^1] = new HeldPivot(moved.Value.TimeUtc.ToUniversalTime(), moved.Value.Kind, moved.Value.Price);
            return Finish(stored, pivots, bars, request);
        }

        if (swings[lastSwing].IsDeveloping)
        {
            Swing open = swings[lastSwing];
            if (!correctedLast && (open.Price != last.Price || open.Kind != last.Kind))
                pivots[^1] = new HeldPivot(open.TimeUtc.ToUniversalTime(), open.Kind, open.Price);
            return Finish(stored, pivots, bars, request);
        }

        if (!CanExtend(stored.Family, pivots.Count))
            return MoveCompletedEnd(stored, pivots, swings, lastSwing, bars, request);

        for (int i = lastSwing + 1; i < swings.Count; i++)
        {
            Swing next = swings[i];
            if (next.Kind == pivots[^1].Kind)
                continue;
            if (!CanExtend(stored.Family, pivots.Count))
                break;

            var candidate = new List<HeldPivot>(pivots)
            {
                new(next.TimeUtc.ToUniversalTime(), next.Kind, next.Price),
            };
            if (!Passes(stored.Family, stored.Direction, candidate, bars, out string failed))
                return new HeldUpdate(stored, true, failed);
            pivots = candidate;
            if (next.IsDeveloping)
                break;
        }

        return Finish(stored, pivots, bars, request);
    }

    private static HeldUpdate MoveCompletedEnd(
        HeldCount stored,
        List<HeldPivot> pivots,
        IReadOnlyList<Swing> swings,
        int lastSwing,
        IReadOnlyList<Bar> bars,
        AnalysisRequest request)
    {
        HeldPivot end = pivots[^1];
        Swing? moved = null;
        for (int i = lastSwing + 1; i < swings.Count; i++)
        {
            if (swings[i].Kind != end.Kind)
                break;
            bool farther = end.Kind == SwingKind.High
                ? swings[i].Price > end.Price
                : swings[i].Price < end.Price;
            if (farther)
                moved = swings[i];
        }

        if (moved is null || IsCorrected(stored, end.TimeUtc))
            return Finish(stored, pivots, bars, request);

        pivots[^1] = new HeldPivot(moved.Value.TimeUtc.ToUniversalTime(), moved.Value.Kind, moved.Value.Price);
        if (!Passes(stored.Family, stored.Direction, pivots, bars, out string failed))
            return new HeldUpdate(stored, true, failed);
        return Finish(stored, pivots, bars, request);
    }

    private static HeldUpdate Finish(HeldCount stored, List<HeldPivot> pivots, IReadOnlyList<Bar> bars, AnalysisRequest request)
    {
        if (!Passes(stored.Family, stored.Direction, pivots, bars, out string failed))
            return new HeldUpdate(stored, true, failed);

        bool endMoved = stored.Tree.Pivots.Count == 0 || stored.Tree.Pivots[^1] != pivots[^1];
        bool endOnLatest = bars.Count > 0 && bars[^1].TimeUtc.ToUniversalTime() == pivots[^1].TimeUtc.ToUniversalTime();
        PatternPhase phase = endOnLatest && !endMoved
            ? stored.Phase
            : PhaseOf(stored.Family, pivots.Count, bars, pivots[^1].TimeUtc);
        IReadOnlyList<HeldWave> children = UpdateChildren(stored, stored.Tree, pivots, phase, bars, request);
        if (Same(stored.Tree.Pivots, pivots) && SameChildren(stored.Tree.Children, children) && stored.Phase == phase)
            return new HeldUpdate(stored, false, "");

        HeldWave tree = stored.Tree with
        {
            Pivots = pivots,
            Phase = phase,
            Children = children,
        };
        HeldCount updated = stored with
        {
            Phase = phase,
            Tree = tree,
            Id = HeldCount.Identity(stored.Family, tree),
        };
        return new HeldUpdate(updated, false, "");
    }

    private static IReadOnlyList<HeldWave> UpdateChildren(
        HeldCount stored,
        HeldWave wave,
        IReadOnlyList<HeldPivot> pivots,
        PatternPhase phase,
        IReadOnlyList<Bar> bars,
        AnalysisRequest request)
    {
        if (pivots.Count < 2)
            return wave.Children;

        bool lastDeveloping = bars.Count > 0 && bars[^1].TimeUtc.ToUniversalTime() == pivots[^1].TimeUtc.ToUniversalTime();
        bool parentOpen = lastDeveloping || phase != PatternPhase.Complete;
        bool combination = wave.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree;
        int waves = combination
            ? Math.Max(wave.Children.Count, wave.Family is PatternFamily.TripleZigzag or PatternFamily.TripleThree ? 3 : 2)
            : pivots.Count - 1;
        if (waves <= 0)
            return wave.Children;
        DiagonalStyle style = StyleOf(wave, pivots, bars);
        var children = new List<HeldWave>();
        HeldPivot? previousEnd = null;
        for (int i = 0; i < waves; i++)
        {
            bool open = parentOpen && i == waves - 1;
            HeldPivot waveStart = combination
                ? previousEnd ?? pivots[0]
                : pivots[i];
            HeldWave? existing = combination
                ? MatchCombinationChild(wave, i, waves, pivots, children, bars, style)
                : wave.Children.FirstOrDefault(child =>
                    child.Pivots.Count > 0 && child.Pivots[0].TimeUtc.ToUniversalTime() == pivots[i].TimeUtc.ToUniversalTime());
            if (existing is { Pivots.Count: > 0 })
                waveStart = existing.Pivots[0];
            HeldPivot waveEnd = combination
                ? CombinationEnd(wave, i, waves, pivots, existing, previousEnd)
                : pivots[Math.Min(i + 1, pivots.Count - 1)];
            bool childOpen = open && existing is not null && ChildStillOpen(existing, waveEnd, bars);
            if (!open && !childOpen && existing is not null && ChildKeeps(wave.Family, i, waves, existing, bars, style) && CombinationLegsPresent(existing))
            {
                children.Add(existing);
                previousEnd = existing.Pivots[^1];
                continue;
            }

            if (existing is not null && (open || childOpen || !CombinationLegsPresent(existing)))
            {
                if (UpdateOpenChild(stored, existing, bars, request, waveEnd) is HeldWave updatedChild
                    && ChildKeeps(wave.Family, i, waves, updatedChild, bars, style)
                    && (ChildStillOpen(updatedChild, waveEnd, bars) || CombinationLegsPresent(updatedChild)))
                {
                    children.Add(updatedChild);
                    previousEnd = updatedChild.Pivots[^1];
                    continue;
                }
            }

            if (combination && LegFromPivots(wave, i, waves, pivots, bars) is HeldWave sliced
                && ChildKeeps(wave.Family, i, waves, sliced, bars, style))
            {
                children.Add(sliced);
                previousEnd = sliced.Pivots[^1];
                continue;
            }

            if (request.ClampedDepth <= 1 || (!open && !childOpen))
            {
                if (existing is not null && ChildKeeps(wave.Family, i, waves, existing, bars, style))
                {
                    children.Add(existing);
                    previousEnd = existing.Pivots[^1];
                }

                continue;
            }

            HeldWave? found = SearchChild(wave, i, waves, waveStart, waveEnd, bars, request, style);
            if (found is not null && !OverlapsLater(wave, found, children))
            {
                children.Add(found);
                previousEnd = found.Pivots[^1];
            }
            else if (existing is not null && ChildKeeps(wave.Family, i, waves, existing, bars, style))
            {
                children.Add(existing);
                previousEnd = existing.Pivots[^1];
            }
        }

        return children;
    }

    private static HeldPivot CombinationEnd(
        HeldWave wave,
        int waveIndex,
        int waves,
        IReadOnlyList<HeldPivot> pivots,
        HeldWave? existing,
        HeldPivot? previousEnd)
    {
        if (waveIndex == waves - 1)
            return pivots[^1];
        if (existing is { Pivots.Count: > 0 })
            return existing.Pivots[^1];

        if (LegSlice(wave.Family, pivots, waveIndex + 1) is HeldPivot[] nextSlice)
            return nextSlice[0];

        DateTime after = (previousEnd ?? pivots[0]).TimeUtc.ToUniversalTime();
        DateTime parentEnd = pivots[^1].TimeUtc.ToUniversalTime();
        HeldWave? next = wave.Children
            .Where(child =>
                child.Pivots.Count > 0
                && child.Pivots[0].TimeUtc.ToUniversalTime() > after
                && child.Pivots[^1].TimeUtc.ToUniversalTime() <= parentEnd)
            .OrderBy(child => child.Pivots[0].TimeUtc)
            .FirstOrDefault();
        return next?.Pivots[0] ?? pivots[^1];
    }

    private static HeldWave? LegFromPivots(HeldWave wave, int waveIndex, int waves, IReadOnlyList<HeldPivot> pivots, IReadOnlyList<Bar> bars)
    {
        if (waveIndex >= waves || LegSlice(wave.Family, pivots, waveIndex) is not HeldPivot[] slice)
            return null;
        if (!Passes(PatternFamily.Zigzag, wave.Direction, slice, bars, out _))
            return null;
        return new HeldWave(
            PatternFamily.Zigzag,
            Degree.Child(wave.Degree),
            wave.Direction,
            PhaseOf(PatternFamily.Zigzag, slice.Length, bars, slice[^1].TimeUtc),
            slice,
            []);
    }

    private static HeldPivot[]? LegSlice(PatternFamily family, IReadOnlyList<HeldPivot> pivots, int waveIndex)
    {
        if (family is not (PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag))
            return null;
        int legs = family == PatternFamily.TripleZigzag ? 3 : 2;
        if (waveIndex < 0 || waveIndex >= legs || pivots.Count != legs * 4)
            return null;
        return pivots.Skip(waveIndex * 4).Take(4).ToArray();
    }

    private static bool OverlapsLater(HeldWave wave, HeldWave found, List<HeldWave> taken)
    {
        if (found.Pivots.Count == 0)
            return true;
        DateTime end = found.Pivots[^1].TimeUtc.ToUniversalTime();
        return wave.Children.Any(child =>
            child.Pivots.Count > 0
            && !taken.Contains(child)
            && child.Pivots[0].TimeUtc.ToUniversalTime() != found.Pivots[0].TimeUtc.ToUniversalTime()
            && child.Pivots[0].TimeUtc.ToUniversalTime() < end
            && child.Pivots[^1].TimeUtc.ToUniversalTime() > found.Pivots[0].TimeUtc.ToUniversalTime());
    }

    private static HeldWave? MatchCombinationChild(
        HeldWave wave,
        int waveIndex,
        int waves,
        IReadOnlyList<HeldPivot> pivots,
        List<HeldWave> taken,
        IReadOnlyList<Bar> bars,
        DiagonalStyle style)
    {
        DateTime parentStart = pivots[0].TimeUtc.ToUniversalTime();
        DateTime parentEnd = pivots[^1].TimeUtc.ToUniversalTime();
        if (waveIndex == waves - 1)
        {
            return wave.Children.LastOrDefault(child =>
                child.Pivots.Count > 0
                && child.Pivots[^1].TimeUtc.ToUniversalTime() == parentEnd
                && !taken.Contains(child));
        }

        if (waveIndex == 0)
        {
            return wave.Children.FirstOrDefault(child =>
                child.Pivots.Count > 0
                && child.Pivots[0].TimeUtc.ToUniversalTime() == parentStart
                && !taken.Contains(child));
        }

        return wave.Children
            .Where(child =>
                child.Pivots.Count > 0
                && !taken.Contains(child)
                && child.Pivots[0].TimeUtc.ToUniversalTime() != parentStart
                && child.Pivots[^1].TimeUtc.ToUniversalTime() != parentEnd
                && SlotKeeps(wave.Family, waveIndex, waves, child, bars, style))
            .OrderBy(child => child.Pivots[0].TimeUtc)
            .FirstOrDefault();
    }

    private static bool ChildStillOpen(HeldWave child, HeldPivot waveEnd, IReadOnlyList<Bar> bars)
    {
        if (child.Pivots.Count == 0)
            return true;
        if (child.Phase != PatternPhase.Complete)
            return true;
        DateTime end = child.Pivots[^1].TimeUtc.ToUniversalTime();
        if (bars.Count > 0 && bars[^1].TimeUtc.ToUniversalTime() == end)
            return true;
        return end != waveEnd.TimeUtc.ToUniversalTime() && waveEnd.TimeUtc.ToUniversalTime() > end;
    }

    private static HeldWave? UpdateOpenChild(HeldCount stored, HeldWave child, IReadOnlyList<Bar> bars, AnalysisRequest request, HeldPivot waveEnd)
    {
        if (child.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
            return UpdateCombinationChild(stored, child, bars, request, waveEnd);

        var childHold = new HeldCount(
            stored.Version,
            HeldCount.Identity(child.Family, child),
            stored.Symbol,
            stored.Period,
            child.Family,
            child.Degree,
            child.Direction,
            child.Phase,
            stored.HoldTimeUtc,
            child,
            stored.CorrectedUtc,
            SwingAtrLength: stored.SwingAtrLength,
            SwingAtrMultiple: stored.SwingAtrMultiple,
            SwingDepth: stored.SwingDepth);
        HeldUpdate update = Update(childHold, bars, request);
        if (update.NeedsReview)
            return null;
        return update.Count.Tree;
    }

    private static HeldWave? UpdateCombinationChild(
        HeldCount stored,
        HeldWave child,
        IReadOnlyList<Bar> bars,
        AnalysisRequest request,
        HeldPivot waveEnd)
    {
        List<HeldPivot> pivots = [.. child.Pivots];
        if (pivots.Count == 0)
            return null;
        if (waveEnd.TimeUtc.ToUniversalTime() > pivots[^1].TimeUtc.ToUniversalTime())
        {
            if (waveEnd.Kind == pivots[^1].Kind)
                pivots[^1] = waveEnd;
            else
                pivots.Add(waveEnd);
        }
        else if (waveEnd.TimeUtc.ToUniversalTime() == pivots[^1].TimeUtc.ToUniversalTime())
            pivots[^1] = waveEnd;
        if (!Passes(child.Family, child.Direction, pivots, bars, out _))
            return null;

        PatternPhase phase = PhaseOf(child.Family, pivots.Count, bars, pivots[^1].TimeUtc);
        HeldWave moved = child with { Pivots = pivots, Phase = phase };
        IReadOnlyList<HeldWave> children = UpdateChildren(stored, moved, pivots, phase, bars, request);
        return moved with { Children = children };
    }

    private static HeldWave? SearchChild(HeldWave parent, int waveIndex, int waves, HeldPivot origin, HeldPivot waveEnd, IReadOnlyList<Bar> bars, AnalysisRequest request, DiagonalStyle style, bool clipEnd = false)
    {
        IReadOnlyList<Swing> swings = ZigZag.Detect(bars, Atr.Reversal(bars, request.AtrLength, request.AtrMultiple));
        var span = swings
            .Where(swing => swing.TimeUtc.ToUniversalTime() >= origin.TimeUtc.ToUniversalTime()
                && (!clipEnd || swing.TimeUtc.ToUniversalTime() <= waveEnd.TimeUtc.ToUniversalTime()))
            .ToList();
        if (span.All(swing => swing.TimeUtc.ToUniversalTime() != origin.TimeUtc.ToUniversalTime()))
            span.Insert(0, HeldSwing(origin, bars));
        if (span.All(swing => swing.TimeUtc.ToUniversalTime() != waveEnd.TimeUtc.ToUniversalTime()))
            span.Add(HeldSwing(waveEnd, bars));
        if (span.Count < 3)
            return null;

        var scanned = ImpulseScanner.Find(bars, span, request.ClampedSwingStep);
        scanned.AddRange(CorrectiveScanner.Find(bars, span, request.ClampedSwingStep));
        scanned.AddRange(TriangleScanner.Find(span, request.ClampedSwingStep, scanned));
        scanned.AddRange(DiagonalScanner.Find(span, request.ClampedSwingStep));
        // Depth 1 finds the open-wave child. A deeper Complete can return no pattern on a short span.
        List<Pattern> built = NestedSearch.Complete(bars, span, scanned, 1, Degree.Child(parent.Degree));
        DateTime endUtc = waveEnd.TimeUtc.ToUniversalTime();
        bool endConfirmed = bars.Count == 0 || bars[^1].TimeUtc.ToUniversalTime() != endUtc;
        if (request.ClampedDepth > 2)
        {
            List<Pattern> nested = NestedSearch.Complete(bars, span, scanned, request.ClampedDepth - 1, Degree.Child(parent.Degree));
            if (PickChild(nested, parent, waveIndex, waves, origin, endUtc, endConfirmed, bars, style) is not null)
                built = nested;
        }

        Pattern? best = PickChild(built, parent, waveIndex, waves, origin, endUtc, endConfirmed, bars, style);
        return best is null ? null : HeldCount.TreeFrom(best);
    }

    private static Swing HeldSwing(HeldPivot pivot, IReadOnlyList<Bar> bars)
    {
        int index = 0;
        for (int i = 0; i < bars.Count; i++)
        {
            if (bars[i].TimeUtc.ToUniversalTime() == pivot.TimeUtc.ToUniversalTime())
                index = bars[i].Index;
        }

        return new Swing(0, index, pivot.TimeUtc.ToUniversalTime(), pivot.Price, pivot.Kind, false);
    }

    private static bool CombinationEndFits(
        PatternFamily parent,
        int waveIndex,
        int waves,
        Pattern pattern,
        DateTime endUtc,
        bool endConfirmed)
    {
        DateTime end = pattern.End.TimeUtc.ToUniversalTime();
        bool combination = parent is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree;
        if (combination && waveIndex < waves - 1)
            return end < endUtc;
        return end == endUtc || !endConfirmed && end <= endUtc;
    }

    private static Pattern? PickChild(
        IReadOnlyList<Pattern> built,
        HeldWave parent,
        int waveIndex,
        int waves,
        HeldPivot origin,
        DateTime endUtc,
        bool endConfirmed,
        IReadOnlyList<Bar> bars,
        DiagonalStyle style) =>
        built
            .Where(pattern => pattern.Origin.TimeUtc.ToUniversalTime() == origin.TimeUtc.ToUniversalTime()
                || parent.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree
                    && pattern.Origin.TimeUtc.ToUniversalTime() >= origin.TimeUtc.ToUniversalTime())
            .Where(pattern => CombinationEndFits(parent.Family, waveIndex, waves, pattern, endUtc, endConfirmed))
            .Where(pattern => CombinationLegEndsOnParentPivot(parent, waveIndex, waves, pattern, endUtc))
            .Where(pattern => FitsSlot(parent.Family, waveIndex, waves, pattern, style))
            .Where(pattern => Passes(pattern.Family, pattern.Direction, pattern.Pivots.Select(pivot => new HeldPivot(pivot.TimeUtc, pivot.Kind, pivot.Price)).ToArray(), bars, out _))
            .OrderByDescending(pattern => pattern.End.TimeUtc.ToUniversalTime() == endUtc)
            .ThenByDescending(pattern =>
                parent.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree
                && waveIndex < waves - 1
                    ? pattern.End.TimeUtc.ToUniversalTime().Ticks
                    : 0)
            .ThenBy(pattern => pattern.Origin.TimeUtc)
            .ThenByDescending(PatternRank.RankingScore)
            .ThenBy(pattern => pattern.End.BarIndex)
            .FirstOrDefault();

    private static bool CombinationLegEndsOnParentPivot(HeldWave parent, int waveIndex, int waves, Pattern pattern, DateTime endUtc)
    {
        if (parent.Family is not (PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
            || waveIndex == waves - 1)
            return true;
        DateTime end = pattern.End.TimeUtc.ToUniversalTime();
        return end < endUtc && parent.Pivots.Any(pivot => pivot.TimeUtc.ToUniversalTime() == end);
    }

    private static bool CombinationLegsPresent(HeldWave child)
    {
        if (child.Family is not (PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree))
            return true;
        int expected = child.Family is PatternFamily.TripleZigzag or PatternFamily.TripleThree ? 3 : 2;
        return child.Children.Count >= expected;
    }

    private static bool ChildKeeps(PatternFamily parent, int waveIndex, int waves, HeldWave child, IReadOnlyList<Bar> bars, DiagonalStyle style)
    {
        if (child.Pivots.Count == 0 || !Passes(child.Family, child.Direction, child.Pivots, bars, out _))
            return false;
        foreach (HeldWave inner in child.Children)
        {
            if (inner.Pivots.Count > 0 && !Passes(inner.Family, inner.Direction, inner.Pivots, bars, out _))
                return false;
        }

        return SlotKeeps(parent, waveIndex, waves, child, bars, style);
    }

    private static bool SlotKeeps(PatternFamily parent, int waveIndex, int waves, HeldWave child, IReadOnlyList<Bar> bars, DiagonalStyle style)
    {
        if (child.Phase != PatternPhase.Complete)
            return true;
        var hold = new HeldCount(1, "", "", "", child.Family, child.Degree, child.Direction, child.Phase, DateTime.UnixEpoch, child);
        Pattern? restored = HeldPattern.Restore(hold, bars, 0.01, 1);
        return restored is null || FitsSlot(parent, waveIndex, waves, restored, style);
    }

    private static DiagonalStyle StyleOf(HeldWave wave, IReadOnlyList<HeldPivot> pivots, IReadOnlyList<Bar> bars)
    {
        if (wave.Family is not (PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal) || pivots.Count != 6)
            return DiagonalStyle.Unassigned;

        Swing[] swings = Map(pivots, bars);
        if (swings.Length != pivots.Count)
            return DiagonalStyle.Unassigned;
        if (Diagonal.Classify(wave.Direction, swings) is null)
            return DiagonalStyle.Unassigned;
        if (wave.Children.Count == 5 && wave.Children.All(child => child.Family == PatternFamily.Zigzag))
            return DiagonalStyle.Ending;
        if (wave.Children.Any(child => child.Family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat
            or PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle
            or PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree))
            return DiagonalStyle.Leading;
        if (wave.Children.Any(child => child.Family == PatternFamily.Impulse))
            return DiagonalStyle.Leading;
        return DiagonalStyle.Ending;
    }

    private static bool FitsSlot(PatternFamily parent, int waveIndex, int waves, Pattern child, DiagonalStyle style)
    {
        WaveSlot slot = parent switch
        {
            PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal => waveIndex switch
            {
                0 => WaveSlot.Wave1,
                1 => WaveSlot.Wave2,
                2 => WaveSlot.Wave3,
                3 => WaveSlot.Wave4,
                _ => WaveSlot.Wave5,
            },
            PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle => waveIndex switch
            {
                0 => WaveSlot.WaveA,
                1 => WaveSlot.WaveB,
                2 => WaveSlot.WaveC,
                3 => WaveSlot.WaveD,
                _ => WaveSlot.WaveE,
            },
            PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree =>
                waveIndex == waves - 1 ? WaveSlot.LastActionary : WaveSlot.WaveA,
            _ => waveIndex switch
            {
                0 => WaveSlot.WaveA,
                1 => WaveSlot.WaveB,
                _ => WaveSlot.WaveC,
            },
        };
        Pattern probe = child.Phase == PatternPhase.Complete ? child : child with { Phase = PatternPhase.Complete };
        if (probe.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal
            && probe.Style == DiagonalStyle.Unassigned)
        {
            probe = probe with
            {
                Style = slot is WaveSlot.Wave1 or WaveSlot.WaveA ? DiagonalStyle.Leading : DiagonalStyle.Ending,
            };
        }
        if (!Structure.Allows(parent, slot, probe, style))
            return false;
        if (parent is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag
            && slot is WaveSlot.WaveA or WaveSlot.LastActionary)
            return probe.Family == PatternFamily.Zigzag;
        return true;
    }

    private static bool SameChildren(IReadOnlyList<HeldWave> left, IReadOnlyList<HeldWave> right)
    {
        if (left.Count != right.Count)
            return false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i].Family != right[i].Family || !Same(left[i].Pivots, right[i].Pivots) || !SameChildren(left[i].Children, right[i].Children))
                return false;
        }

        return true;
    }

    public static bool Holds(HeldCount stored, IReadOnlyList<HeldPivot> pivots, IReadOnlyList<Bar> bars, out string failed) =>
        Passes(stored.Family, stored.Direction, pivots, bars, out failed);

    public static IEnumerable<HeldPivot> AllPivots(HeldWave wave)
    {
        foreach (HeldPivot pivot in wave.Pivots)
            yield return pivot;
        foreach (HeldWave child in wave.Children)
        {
            foreach (HeldPivot pivot in AllPivots(child))
                yield return pivot;
        }
    }

    public static bool TryCorrect(
        HeldCount stored,
        DateTime pivotTimeUtc,
        HeldPivot moved,
        IReadOnlyList<Bar> bars,
        AnalysisRequest request,
        out HeldCount corrected,
        out string failed)
    {
        corrected = stored;
        failed = "";
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(request);
        request = stored.HoldRequest(request);
        DateTime oldTime = pivotTimeUtc.ToUniversalTime();
        if (!TryReplace(stored.Tree, oldTime, moved, bars, request, parentPivot: true, out HeldWave tree, out failed))
            return false;

        var times = (stored.CorrectedUtc ?? [])
            .Where(time => time.ToUniversalTime() != oldTime)
            .Append(moved.TimeUtc.ToUniversalTime())
            .Distinct()
            .ToArray();
        bool endMoved = stored.Tree.Pivots.Count == 0 || stored.Tree.Pivots[^1] != tree.Pivots[^1];
        bool endOnLatest = bars.Count > 0 && tree.Pivots.Count > 0
            && bars[^1].TimeUtc.ToUniversalTime() == tree.Pivots[^1].TimeUtc.ToUniversalTime();
        PatternPhase phase = endOnLatest && !endMoved
            ? stored.Phase
            : PhaseOf(stored.Family, tree.Pivots.Count, bars, tree.Pivots[^1].TimeUtc);
        tree = tree with { Phase = phase };
        corrected = stored with
        {
            Tree = tree,
            Phase = phase,
            Id = HeldCount.Identity(stored.Family, tree),
            CorrectedUtc = times,
        };
        return true;
    }

    private static bool TryReplace(
        HeldWave wave,
        DateTime oldTime,
        HeldPivot moved,
        IReadOnlyList<Bar> bars,
        AnalysisRequest request,
        bool parentPivot,
        out HeldWave replaced,
        out string failed)
    {
        replaced = wave;
        failed = "";
        int index = -1;
        for (int i = 0; i < wave.Pivots.Count; i++)
        {
            if (wave.Pivots[i].TimeUtc.ToUniversalTime() == oldTime)
                index = i;
        }

        if (index >= 0)
        {
            DateTime previous = index == 0 ? DateTime.MinValue : wave.Pivots[index - 1].TimeUtc;
            DateTime next = index == wave.Pivots.Count - 1 ? DateTime.MaxValue : wave.Pivots[index + 1].TimeUtc;
            if (moved.TimeUtc <= previous || moved.TimeUtc >= next)
            {
                failed = "The pivot stays between its neighbors.";
                return false;
            }

            HeldPivot[] pivots = wave.Pivots.ToArray();
            pivots[index] = moved;
            if (!Alternates(pivots))
            {
                failed = "Pivot sequence";
                return false;
            }

            if (!Passes(wave.Family, wave.Direction, pivots, bars, out failed))
                return false;

            HeldWave[] children = wave.Children
                .Select(child => Retarget(child, oldTime, moved, bars))
                .Where(child => child is not null)
                .Select(child => child!)
                .ToArray();
            HeldWave candidate = wave with { Pivots = pivots, Children = children };
            replaced = RebuildAdjacent(candidate, index, bars, request);
            return true;
        }

        var rebuilt = new List<HeldWave>();
        bool found = false;
        foreach (HeldWave child in wave.Children)
        {
            if (!found && TryReplace(child, oldTime, moved, bars, request, parentPivot: false, out HeldWave updated, out failed))
            {
                rebuilt.Add(updated);
                found = true;
                continue;
            }

            if (failed.Length > 0)
                return false;
            rebuilt.Add(child);
        }

        if (!found)
        {
            failed = parentPivot ? "That pivot is not on the held count." : "";
            return false;
        }

        replaced = wave with { Children = rebuilt };
        return true;
    }

    private static HeldWave? Retarget(HeldWave child, DateTime oldTime, HeldPivot moved, IReadOnlyList<Bar> bars)
    {
        if (child.Pivots.Count == 0)
            return child;
        bool start = child.Pivots[0].TimeUtc.ToUniversalTime() == oldTime;
        bool end = child.Pivots[^1].TimeUtc.ToUniversalTime() == oldTime;
        if (!start && !end)
            return ReplaceShared(child, oldTime, moved);

        HeldPivot[] pivots = child.Pivots.ToArray();
        if (start)
            pivots[0] = moved;
        if (end)
            pivots[^1] = moved;
        if (!Ordered(pivots) || !Alternates(pivots) || !Passes(child.Family, child.Direction, pivots, bars, out _))
            return null;
        HeldWave[] inner = child.Children.Select(item => Retarget(item, oldTime, moved, bars)).Where(item => item is not null).Select(item => item!).ToArray();
        return child with { Pivots = pivots, Children = inner };
    }

    private static HeldWave ReplaceShared(HeldWave wave, DateTime oldTime, HeldPivot moved)
    {
        HeldPivot[] pivots = wave.Pivots
            .Select(pivot => pivot.TimeUtc.ToUniversalTime() == oldTime ? moved : pivot)
            .ToArray();
        HeldWave[] children = wave.Children.Select(child => ReplaceShared(child, oldTime, moved)).ToArray();
        return wave with { Pivots = pivots, Children = children };
    }

    private static HeldWave RebuildAdjacent(HeldWave wave, int pivotIndex, IReadOnlyList<Bar> bars, AnalysisRequest request)
    {
        if (request.ClampedDepth <= 1 || wave.Pivots.Count < 2)
            return wave;

        int waves = wave.Pivots.Count - 1;
        var children = wave.Children.ToList();
        for (int i = Math.Max(0, pivotIndex - 1); i <= Math.Min(waves - 1, pivotIndex); i++)
        {
            HeldPivot origin = wave.Pivots[i];
            HeldPivot end = wave.Pivots[i + 1];
            children.RemoveAll(child => child.Pivots.Count > 0
                && child.Pivots[0].TimeUtc.ToUniversalTime() == origin.TimeUtc.ToUniversalTime()
                && (!Ordered(child.Pivots) || child.Pivots[^1].TimeUtc.ToUniversalTime() != end.TimeUtc.ToUniversalTime()));
            if (children.Any(child => child.Pivots.Count > 0 && child.Pivots[0].TimeUtc.ToUniversalTime() == origin.TimeUtc.ToUniversalTime()))
                continue;
            HeldWave? found = SearchChild(wave, i, waves, origin, end, bars, request, StyleOf(wave, wave.Pivots, bars), clipEnd: true);
            if (found is not null)
                children.Add(found);
        }

        return wave with { Children = children.OrderBy(child => child.Pivots.Count == 0 ? DateTime.MaxValue : child.Pivots[0].TimeUtc).ToArray() };
    }

    private static bool Ordered(IReadOnlyList<HeldPivot> pivots)
    {
        for (int i = 1; i < pivots.Count; i++)
        {
            if (pivots[i].TimeUtc.ToUniversalTime() <= pivots[i - 1].TimeUtc.ToUniversalTime())
                return false;
        }

        return true;
    }

    private static bool Alternates(IReadOnlyList<HeldPivot> pivots)
    {
        for (int i = 1; i < pivots.Count; i++)
        {
            if (pivots[i].Kind == pivots[i - 1].Kind)
                return false;
        }

        return true;
    }

    private static bool IsCorrected(HeldCount stored, DateTime timeUtc)
    {
        if (stored.CorrectedUtc is null)
            return false;
        DateTime utc = timeUtc.ToUniversalTime();
        return stored.CorrectedUtc.Any(time => time.ToUniversalTime() == utc);
    }

    private static bool Passes(PatternFamily family, WaveDirection direction, IReadOnlyList<HeldPivot> pivots, IReadOnlyList<Bar> bars, out string failed)
    {
        failed = "";
        Swing[] swings = Map(pivots, bars);
        if (swings.Length != pivots.Count)
        {
            failed = "The pivot bar is missing.";
            return false;
        }

        if (family == PatternFamily.Impulse)
            return ImpulseHolds(direction, swings, bars, out failed);

        if (family == PatternFamily.Zigzag && swings.Length >= 3)
        {
            int sign = PriceMath.Sign(direction);
            bool beyond = sign > 0
                ? PriceMath.Less(swings[2].Price, swings[0].Price)
                : PriceMath.Greater(swings[2].Price, swings[0].Price);
            if (beyond)
            {
                failed = "Wave B does not pass the start of wave A.";
                return false;
            }
        }

        if (family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat
            && swings.Length == 4
            && Corrective.Monowaves(direction, swings).All(item => item.Family != family))
        {
            failed = family.ToString();
            return false;
        }

        if (family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal
            && swings.Length == 6
            && (Diagonal.Classify(direction, swings) is not Pattern diagonal || diagonal.Family != family))
        {
            failed = family.ToString();
            return false;
        }

        if (family is PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle
            && swings.Length == 6
            && (Triangle.Classify(direction, swings) is not Pattern triangle || triangle.Family != family))
        {
            failed = family.ToString();
            return false;
        }

        if (family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
        {
            int expected = family is PatternFamily.TripleZigzag or PatternFamily.TripleThree ? 12 : 8;
            if (swings.Length == expected && !CombinationHolds(family, direction, swings, bars))
            {
                failed = family.ToString();
                return false;
            }
        }

        return true;
    }

    private static bool CombinationHolds(PatternFamily family, WaveDirection direction, Swing[] swings, IReadOnlyList<Bar> bars)
    {
        int step = Math.Max(1, swings.Length);
        List<Pattern> found = CorrectiveScanner.Find(bars, swings, step);
        if (family is PatternFamily.DoubleThree or PatternFamily.TripleThree)
            found.AddRange(TriangleScanner.Find(swings, step, found));
        return found.Any(pattern =>
            pattern.Family == family
            && pattern.Direction == direction
            && pattern.Origin.TimeUtc.ToUniversalTime() == swings[0].TimeUtc.ToUniversalTime()
            && pattern.End.TimeUtc.ToUniversalTime() == swings[^1].TimeUtc.ToUniversalTime()
            && pattern.Pivots.Count == swings.Length);
    }

    private static bool ImpulseHolds(WaveDirection direction, IReadOnlyList<Swing> pivots, IReadOnlyList<Bar> bars, out string failed)
    {
        failed = "";
        int sign = PriceMath.Sign(direction);
        if (pivots.Count >= 3)
        {
            bool holds = sign > 0
                ? PriceMath.Greater(pivots[2].Price, pivots[0].Price)
                : PriceMath.Less(pivots[2].Price, pivots[0].Price);
            if (!holds)
            {
                failed = "Wave 2 does not retrace 100% or more of wave 1.";
                return false;
            }
        }

        if (pivots.Count >= 4)
        {
            bool exceeds = sign > 0
                ? PriceMath.Greater(pivots[3].Price, pivots[1].Price)
                : PriceMath.Less(pivots[3].Price, pivots[1].Price);
            if (!exceeds)
            {
                failed = "Wave 3's extreme exceeds wave 1's extreme.";
                return false;
            }
        }

        if (pivots.Count >= 5 && !Wave4Holds(bars, direction, pivots))
        {
            failed = "Wave 4 does not enter wave 1 price territory.";
            return false;
        }

        if (pivots.Count >= 6)
        {
            ImpulseInspection inspection = Impulse.Inspect(direction, pivots.Take(6).ToArray());
            RuleCheck? rule = inspection.Rules.FirstOrDefault(item => item.Required && !item.Passed);
            if (rule is not null || !inspection.IsValid)
            {
                failed = rule?.Rule ?? "Pivot sequence";
                return false;
            }
        }

        return true;
    }

    private static bool Wave4Holds(IReadOnlyList<Bar> bars, WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        Swing wave1 = pivots[1];
        Swing wave3 = pivots[3];
        Swing wave4 = pivots[4];
        double extreme = direction == WaveDirection.Bullish ? double.PositiveInfinity : double.NegativeInfinity;
        for (int i = 0; i < bars.Count; i++)
        {
            if (bars[i].Index <= wave3.BarIndex || bars[i].Index > wave4.BarIndex)
                continue;
            extreme = direction == WaveDirection.Bullish ? Math.Min(extreme, bars[i].Low) : Math.Max(extreme, bars[i].High);
        }

        if (direction == WaveDirection.Bullish)
            return PriceMath.Greater(wave4.Price, wave1.Price)
                && (double.IsInfinity(extreme) || extreme > wave1.Price + PriceMath.Epsilon(wave1.Price));

        return PriceMath.Less(wave4.Price, wave1.Price)
            && (double.IsInfinity(extreme) || extreme < wave1.Price - PriceMath.Epsilon(wave1.Price));
    }

    private static bool CanExtend(PatternFamily family, int pivotCount) => family switch
    {
        PatternFamily.Impulse or PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal => pivotCount < 6,
        PatternFamily.Zigzag => pivotCount < 4,
        PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat => pivotCount < 4,
        PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle => pivotCount < 6,
        PatternFamily.DoubleZigzag or PatternFamily.DoubleThree => false,
        PatternFamily.TripleZigzag or PatternFamily.TripleThree => false,
        _ => pivotCount < 12,
    };

    private static PatternPhase PhaseOf(PatternFamily family, int pivotCount, IReadOnlyList<Bar> bars, DateTime endTime)
    {
        bool developing = bars.Count > 0 && bars[^1].TimeUtc.ToUniversalTime() == endTime.ToUniversalTime();
        if (family == PatternFamily.Impulse)
        {
            if (pivotCount >= 6 && !developing)
                return PatternPhase.Complete;
            return pivotCount switch
            {
                <= 2 => PatternPhase.Wave1,
                3 => PatternPhase.Wave2,
                4 => PatternPhase.Wave3,
                5 => PatternPhase.Wave4,
                _ => PatternPhase.Wave5,
            };
        }

        if (pivotCount >= 4 && !developing && family is PatternFamily.Zigzag or PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
            return PatternPhase.Complete;
        if (pivotCount >= 6 && !developing && family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal
            or PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle)
            return PatternPhase.Complete;
        if (!developing && family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
            return PatternPhase.Complete;
        return pivotCount <= 2 ? PatternPhase.WaveA : pivotCount == 3 ? PatternPhase.WaveB : PatternPhase.WaveC;
    }

    private static bool MissingPivotBar(HeldCount stored, IReadOnlyList<Bar> bars)
    {
        foreach (HeldPivot pivot in stored.Tree.Pivots)
        {
            if (!HasBar(bars, pivot.TimeUtc))
                return true;
        }

        foreach (HeldWave child in stored.Tree.Children)
        {
            if (MissingWaveBar(child, bars))
                return true;
        }

        return false;
    }

    private static bool MissingWaveBar(HeldWave wave, IReadOnlyList<Bar> bars)
    {
        foreach (HeldPivot pivot in wave.Pivots)
        {
            if (!HasBar(bars, pivot.TimeUtc))
                return true;
        }

        foreach (HeldWave child in wave.Children)
        {
            if (MissingWaveBar(child, bars))
                return true;
        }

        return false;
    }

    private static bool HasBar(IReadOnlyList<Bar> bars, DateTime timeUtc)
    {
        DateTime utc = timeUtc.ToUniversalTime();
        for (int i = 0; i < bars.Count; i++)
        {
            if (bars[i].TimeUtc.ToUniversalTime() == utc)
                return true;
        }

        return false;
    }

    private static Swing? MovedEnd(IReadOnlyList<Swing> swings, IReadOnlyList<HeldPivot> pivots)
    {
        if (pivots.Count < 2)
            return null;
        HeldPivot previous = pivots[^2];
        HeldPivot last = pivots[^1];
        for (int i = swings.Count - 1; i >= 0; i--)
        {
            if (swings[i].TimeUtc.ToUniversalTime() <= previous.TimeUtc.ToUniversalTime())
                break;
            if (swings[i].Kind == last.Kind)
                return swings[i];
        }

        return null;
    }

    private static int IndexOf(IReadOnlyList<Swing> swings, DateTime timeUtc)
    {
        DateTime utc = timeUtc.ToUniversalTime();
        for (int i = 0; i < swings.Count; i++)
        {
            if (swings[i].TimeUtc.ToUniversalTime() == utc)
                return i;
        }

        return -1;
    }

    private static Swing[] Map(IReadOnlyList<HeldPivot> pivots, IReadOnlyList<Bar> bars)
    {
        var swings = new Swing[pivots.Count];
        for (int i = 0; i < pivots.Count; i++)
        {
            int bar = -1;
            for (int b = 0; b < bars.Count; b++)
            {
                if (bars[b].TimeUtc.ToUniversalTime() == pivots[i].TimeUtc.ToUniversalTime())
                {
                    bar = b;
                    break;
                }
            }

            if (bar < 0)
                return [];
            swings[i] = new Swing(i, bars[bar].Index, pivots[i].TimeUtc, pivots[i].Price, pivots[i].Kind, false);
        }

        return swings;
    }

    private static bool Same(IReadOnlyList<HeldPivot> left, IReadOnlyList<HeldPivot> right)
    {
        if (left.Count != right.Count)
            return false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i] != right[i])
                return false;
        }

        return true;
    }
}
