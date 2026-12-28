namespace ElliottWave;

/// <summary>
/// Rebuilds a paintable pattern from a stored hold. Bar indexes come from the current bars.
/// The hold identity stays the stored pivot times, kinds, and prices.
/// </summary>
public static class HeldPattern
{
    public static Pattern? Restore(HeldCount held, IReadOnlyList<Bar> bars, double tick, double atr)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(bars);
        Pattern? restored = RestoreWave(held.Tree, bars, tick);
        if (restored is null)
            return null;

        bool visitDeveloping = held.Tree.Pivots.Count > 0
            && held.Tree.Pivots[^1].TimeUtc.ToUniversalTime() == (held.VisitTimeUtc ?? held.HoldTimeUtc).ToUniversalTime();
        restored = restored with
        {
            Family = held.Family,
            Degree = held.Degree,
            Direction = held.Direction,
            Phase = held.Phase,
            VisitDeveloping = visitDeveloping,
        };
        DateTime visitTime = (held.VisitTimeUtc ?? held.HoldTimeUtc).ToUniversalTime();
        bool frozenVisit = held.VisitAtr is double storedAtr
            && double.IsFinite(storedAtr)
            && held.Tree.Pivots.All(pivot => pivot.TimeUtc.ToUniversalTime() <= visitTime);
        double zoneAtr = frozenVisit ? held.VisitAtr!.Value : atr;
        restored = GuidelinePass.Apply([restored], tick, zoneAtr)[0];
        int latest = bars.Count == 0 ? -1 : bars[^1].Index;
        restored = LiveRules.Apply(restored, tick, latest);
        return frozenVisit ? restored with { VisitAtr = zoneAtr, VisitDeveloping = visitDeveloping } : restored;
    }

    private static Pattern? RestoreWave(HeldWave wave, IReadOnlyList<Bar> bars, double tick)
    {
        Swing[]? pivots = Map(wave.Pivots, bars);
        if (pivots is null)
            return null;

        var children = new List<Pattern>(wave.Children.Count);
        foreach (HeldWave child in wave.Children)
        {
            Pattern? restoredChild = RestoreWave(child, bars, tick);
            if (restoredChild is null)
                return null;
            children.Add(restoredChild);
        }

        Pattern pattern = Decorate(wave, pivots, bars);
        pattern = pattern with
        {
            Family = wave.Family,
            Degree = wave.Degree,
            Direction = wave.Direction,
            Phase = wave.Phase,
            Children = children,
            Status = wave.Phase == PatternPhase.Complete && !pivots[^1].IsDeveloping
                ? PivotStatus.Confirmed
                : PivotStatus.Developing,
        };
        if (IsCombination(wave.Family) && wave.Phase == PatternPhase.Complete && children.Count > 0)
            pattern = pattern with { Fibs = CombinationFibs(wave.Family, children), Channels = children.SelectMany(child => child.Channels).ToArray() };
        int latest = bars.Count == 0 ? -1 : bars[^1].Index;
        return LiveRules.Apply(pattern, tick, latest);
    }

    private static bool IsCombination(PatternFamily family) =>
        family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree;

    private static FibEvidence[] CombinationFibs(PatternFamily family, IReadOnlyList<Pattern> children)
    {
        var fibs = new List<FibEvidence>();
        foreach (Pattern child in children)
            fibs.AddRange(child.Fibs);

        if (family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag)
        {
            Pattern? previous = null;
            foreach (Pattern child in children)
            {
                if (previous is not null && previous.Direction == child.Direction)
                {
                    fibs.AddRange(CorrectiveScorer.YVersusW(previous, child).Fibs);
                    break;
                }

                if (previous is null || previous.Direction == child.Direction)
                    previous = child;
            }
        }
        else if (family == PatternFamily.DoubleThree && children.Count >= 2)
        {
            Pattern w = children[0];
            Pattern y = children[1];
            double x = Math.Abs(y.Origin.Price - w.End.Price);
            double wLength = Math.Abs(w.End.Price - w.Origin.Price);
            fibs.Add(new FibEvidence(
                "Combination X",
                w.End.TimeUtc,
                y.Origin.TimeUtc,
                w.End.Price,
                y.Origin.Price,
                1,
                wLength > 0 ? x / wLength : 0,
                0));
        }

        return fibs.ToArray();
    }

    private static Pattern Decorate(HeldWave wave, IReadOnlyList<Swing> pivots, IReadOnlyList<Bar> bars)
    {
        if (wave.Family == PatternFamily.Impulse && pivots.Count == 6)
        {
            ImpulseInspection inspection = Impulse.Inspect(wave.Direction, pivots);
            ScoredImpulse scored = ImpulseScorer.Score(wave.Direction, pivots, inspection, bars);
            return new Pattern(
                wave.Family,
                wave.Direction,
                wave.Degree,
                pivots,
                [],
                wave.Phase,
                pivots[^1].IsDeveloping ? PivotStatus.Developing : PivotStatus.Confirmed,
                inspection.Truncated,
                scored.Score,
                scored.Denominator <= 0 ? 0 : Math.Clamp((100 * (scored.Score + scored.Penalty) / scored.Denominator) - scored.Penalty, 0, 100),
                inspection.InvalidationPrice,
                inspection.InvalidationRule,
                inspection.Rules,
                scored.Fibs,
                scored.Channels,
                GuidelineDenominator: scored.Denominator,
                GuidelinePenalty: scored.Penalty);
        }

        if (wave.Family is PatternFamily.Zigzag or PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat
            && pivots.Count == 4)
        {
            Pattern? match = Corrective.Monowaves(wave.Direction, pivots).FirstOrDefault(item => item.Family == wave.Family);
            if (match is not null)
                return match with { Degree = wave.Degree, Phase = wave.Phase };
        }

        if (wave.Family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal
            && Diagonal.Classify(wave.Direction, pivots) is Pattern diagonal
            && diagonal.Family == wave.Family)
            return diagonal with { Degree = wave.Degree, Phase = wave.Phase };

        if (wave.Family is PatternFamily.ContractingTriangle or PatternFamily.BarrierTriangle or PatternFamily.ExpandingTriangle
            && Triangle.Classify(wave.Direction, pivots) is Pattern triangle
            && triangle.Family == wave.Family)
            return triangle with { Degree = wave.Degree, Phase = wave.Phase };

        if (wave.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree
            && pivots.Count >= 4
            && wave.Phase == PatternPhase.Complete)
        {
            CorrectiveScorer.Scored scored = CorrectiveScorer.Score(wave.Family, wave.Direction, pivots);
            return Corrective.Join(wave.Family, wave.Direction, pivots, scored, wave.Family.ToString()) with
            {
                Degree = wave.Degree,
                Phase = wave.Phase,
            };
        }

        Pattern bare = new(
            wave.Family,
            wave.Direction,
            wave.Degree,
            pivots,
            [],
            wave.Phase,
            wave.Phase == PatternPhase.Complete ? PivotStatus.Confirmed : PivotStatus.Developing,
            false,
            0,
            0,
            double.NaN,
            "",
            [],
            [],
            []);
        return PhaseScore.Apply(bare, bars);
    }

    private static Swing[]? Map(IReadOnlyList<HeldPivot> pivots, IReadOnlyList<Bar> bars)
    {
        if (pivots.Count == 0)
            return null;

        var swings = new Swing[pivots.Count];
        for (int i = 0; i < pivots.Count; i++)
        {
            HeldPivot pivot = pivots[i];
            int bar = IndexOf(bars, pivot.TimeUtc);
            if (bar < 0)
                return null;

            bool developing = i == pivots.Count - 1 && bars.Count > 0 && bar == bars[^1].Index;
            swings[i] = new Swing(i, bars[bar].Index, pivot.TimeUtc.ToUniversalTime(), pivot.Price, pivot.Kind, developing);
        }

        return swings;
    }

    private static int IndexOf(IReadOnlyList<Bar> bars, DateTime timeUtc)
    {
        DateTime utc = timeUtc.ToUniversalTime();
        for (int i = 0; i < bars.Count; i++)
        {
            if (bars[i].TimeUtc.ToUniversalTime() == utc)
                return i;
        }

        return -1;
    }
}
