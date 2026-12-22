namespace ElliottWave;

/// <summary>
/// In-progress hypotheses that end on the latest swing.
/// Wave 3 shortest waits until wave 5 exists. Overlap waits until wave 4 exists.
/// </summary>
public static class PhaseBuilder
{
    public static List<Pattern> Build(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        string degree,
        int latestBar,
        int depth = 1,
        IReadOnlyList<Pattern>? nested = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(swings);
        var found = new List<Pattern>();
        if (swings.Count < 2)
            return found;
        nested ??= [];

        int max = Math.Min(6, swings.Count);
        for (int length = 2; length <= max; length++)
        {
            Swing[] pivots = swings.Skip(swings.Count - length).ToArray();
            if (!Alternates(pivots) || !TryDirection(pivots, out WaveDirection direction))
                continue;

            AddImpulse(bars, pivots, direction, degree, found);
            AddZigzag(pivots, direction, degree, found);
            AddFlat(pivots, direction, degree, found);
            AddDiagonal(pivots, direction, degree, found);
            if (length == 5)
                AddTriangle(pivots, direction, degree, found);
        }

        AddCombination(swings, degree, found);
        _ = latestBar;
        if (depth < 2)
            return found;

        var nestedPhases = new List<Pattern>();
        foreach (Pattern phase in found)
        {
            Pattern? attached = AttachChildren(phase, nested, depth >= 3);
            if (attached is not null)
                nestedPhases.Add(attached);
        }

        return nestedPhases;
    }

    private static void AddImpulse(IReadOnlyList<Bar> bars, Swing[] pivots, WaveDirection direction, string degree, List<Pattern> found)
    {
        if (pivots.Length < 2 || pivots.Length > 6 || !LegsFollow(pivots, direction))
            return;

        int sign = PriceMath.Sign(direction);
        if (pivots.Length >= 3 && !HoldsOrigin(pivots[2].Price, pivots[0].Price, sign))
            return;
        if (pivots.Length >= 4 && !Exceeds(pivots[3].Price, pivots[1].Price, sign))
            return;
        if (pivots.Length >= 5 && !Exceeds(pivots[4].Price, pivots[1].Price, sign))
            return;
        if (pivots.Length >= 5 && !WickHolds(bars, direction, pivots[1], pivots[3], pivots[4]))
            return;
        if (pivots.Length == 6 && !Impulse.Inspect(direction, DevelopingEnd(pivots)).IsValid)
            return;
        if (pivots.Length >= 3 && !OriginHolds(bars, direction, pivots))
            return;

        // A finished six-pivot impulse is the scanner's job. A developing end is still wave 5.
        if (pivots.Length == 6 && !pivots[^1].IsDeveloping)
            return;

        PatternPhase phase = pivots.Length switch
        {
            2 => PatternPhase.Wave1,
            3 => PatternPhase.Wave2,
            4 => PatternPhase.Wave3,
            5 => PatternPhase.Wave4,
            _ => PatternPhase.Wave5,
        };
        found.Add(Make(PatternFamily.Impulse, direction, degree, pivots, phase, "Impulse phase holds the rules that apply so far."));
    }

    private static void AddZigzag(Swing[] pivots, WaveDirection direction, string degree, List<Pattern> found)
    {
        if (pivots.Length is < 2 or > 3 || !LegsFollow(pivots, direction))
            return;

        if (pivots.Length == 3)
        {
            int sign = PriceMath.Sign(direction);
            bool beyond = sign > 0
                ? PriceMath.Less(pivots[2].Price, pivots[0].Price)
                : PriceMath.Greater(pivots[2].Price, pivots[0].Price);
            if (beyond)
                return;
        }

        PatternPhase phase = pivots.Length == 2 ? PatternPhase.WaveA : PatternPhase.WaveB;
        found.Add(Make(PatternFamily.Zigzag, direction, degree, pivots, phase, "Zigzag phase holds the origin."));
    }

    private static void AddFlat(Swing[] pivots, WaveDirection direction, string degree, List<Pattern> found)
    {
        if (pivots.Length is < 3 or > 4 || !LegsFollow(pivots, direction))
            return;

        double waveA = Math.Abs(pivots[1].Price - pivots[0].Price);
        double waveB = Math.Abs(pivots[2].Price - pivots[1].Price);
        if (waveA <= PriceMath.Epsilon(waveA) || waveB + PriceMath.Epsilon(waveA) < 0.90 * waveA)
            return;

        PatternPhase phase = pivots.Length == 3 ? PatternPhase.WaveB : PatternPhase.WaveC;
        int sign = PriceMath.Sign(direction);
        bool beyond = sign > 0
            ? PriceMath.Less(pivots[2].Price, pivots[0].Price)
            : PriceMath.Greater(pivots[2].Price, pivots[0].Price);
        PatternFamily family = PatternFamily.RegularFlat;
        if (beyond)
            family = PatternFamily.ExpandedFlat;
        if (pivots.Length == 4)
        {
            Pattern? shaped = Corrective.Monowaves(direction, pivots)
                .FirstOrDefault(candidate => candidate.Family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat);
            if (shaped is null)
                return;
            family = shaped.Family;
        }

        found.Add(Make(family, direction, degree, pivots, phase, "Flat phase has retraced at least 90 percent."));
    }

    private static void AddDiagonal(Swing[] pivots, WaveDirection direction, string degree, List<Pattern> found)
    {
        if (pivots.Length is < 2 or > 6 || !LegsFollow(pivots, direction))
            return;

        int sign = PriceMath.Sign(direction);
        if (pivots.Length >= 3 && !HoldsOrigin(pivots[2].Price, pivots[0].Price, sign))
            return;

        // Overlap is required only once wave 4 exists. Wave 4 may enter wave 1 and may not pass the origin.
        if (pivots.Length >= 4 && !Exceeds(pivots[3].Price, pivots[1].Price, sign))
            return;
        if (pivots.Length >= 5 && !DiagonalOverlap(direction, pivots[0], pivots[1], pivots[4]))
            return;

        PatternFamily? family = null;
        if (pivots.Length <= 3)
            family = PatternFamily.ContractingDiagonal;
        else
        {
            double wave1 = Math.Abs(pivots[1].Price - pivots[0].Price);
            double wave3 = Math.Abs(pivots[3].Price - pivots[2].Price);
            bool contracting = wave3 < wave1;
            bool expanding = wave3 > wave1;
            if (pivots.Length >= 5)
            {
                double wave2 = Math.Abs(pivots[2].Price - pivots[1].Price);
                double wave4 = Math.Abs(pivots[4].Price - pivots[3].Price);
                contracting = contracting && wave4 < wave2;
                expanding = expanding && wave4 > wave2;
            }

            if (contracting)
                family = PatternFamily.ContractingDiagonal;
            else if (expanding)
                family = PatternFamily.ExpandingDiagonal;
        }

        if (family is null)
            return;

        if (pivots.Length >= 5 && !BoundariesHold(family.Value, pivots))
            return;

        if (pivots.Length == 6)
        {
            Pattern? classified = Diagonal.Classify(direction, DevelopingEnd(pivots));
            if (classified is null || classified.Family != family)
                return;
        }

        if (pivots.Length == 6 && !pivots[^1].IsDeveloping)
            return;

        PatternPhase phase = pivots.Length switch
        {
            2 => PatternPhase.Wave1,
            3 => PatternPhase.Wave2,
            4 => PatternPhase.Wave3,
            5 => PatternPhase.Wave4,
            _ => PatternPhase.Wave5,
        };
        found.Add(Make(family.Value, direction, degree, pivots, phase, "Diagonal phase holds the rules that apply so far."));
    }

    private static void AddTriangle(Swing[] pivots, WaveDirection direction, string degree, List<Pattern> found)
    {
        if (pivots.Length != 5 || !LegsFollow(pivots, direction))
            return;

        int sign = PriceMath.Sign(direction);
        bool cPassesA = Passes(direction, pivots[3].Price, pivots[1].Price);
        bool dPassesB = Passes(direction == WaveDirection.Bullish ? WaveDirection.Bearish : WaveDirection.Bullish, pivots[4].Price, pivots[2].Price);
        double high = pivots.Skip(1).Max(pivot => pivot.Price);
        double low = pivots.Skip(1).Min(pivot => pivot.Price);
        double height = high - low;
        if (height <= PriceMath.Epsilon(high))
            return;

        bool flatAC = Math.Abs(pivots[3].Price - pivots[1].Price) <= 0.25 * height;
        bool flatBD = Math.Abs(pivots[4].Price - pivots[2].Price) <= 0.25 * height;
        bool converges = Converges(pivots[1], pivots[3], pivots[2], pivots[4]);
        bool diverges = Diverges(pivots[1], pivots[3], pivots[2], pivots[4]);

        PatternFamily? family = null;
        if (diverges && cPassesA && dPassesB)
            family = PatternFamily.ExpandingTriangle;
        else if (flatAC != flatBD && converges)
            family = PatternFamily.BarrierTriangle;
        else if (converges && !cPassesA && !dPassesB)
            family = PatternFamily.ContractingTriangle;

        if (family is null)
            return;

        found.Add(Make(family.Value, direction, degree, pivots, PatternPhase.WaveD, "Triangle phase is waiting for wave E."));
    }

    private static bool Passes(WaveDirection direction, double price, double limit) =>
        direction == WaveDirection.Bullish ? PriceMath.Greater(price, limit) : PriceMath.Less(price, limit);

    private static bool PassesOrigin(WaveDirection direction, double price, double origin) =>
        direction == WaveDirection.Bullish ? PriceMath.Less(price, origin) : PriceMath.Greater(price, origin);

    private static bool DiagonalOverlap(WaveDirection direction, Swing origin, Swing wave1, Swing wave4)
    {
        bool inside = direction == WaveDirection.Bullish
            ? !PriceMath.Greater(wave4.Price, wave1.Price)
            : !PriceMath.Less(wave4.Price, wave1.Price);
        bool beyondOrigin = direction == WaveDirection.Bullish
            ? PriceMath.Less(wave4.Price, origin.Price)
            : PriceMath.Greater(wave4.Price, origin.Price);
        return inside && !beyondOrigin;
    }

    private static bool Converges(Swing endA, Swing endC, Swing endB, Swing endD) =>
        Intersection(endA, endC, endB, endD) > Math.Max(endC.X, endD.X);

    private static bool Diverges(Swing endA, Swing endC, Swing endB, Swing endD) =>
        Intersection(endA, endC, endB, endD) < Math.Min(endA.X, endB.X);

    private static double Intersection(Swing start1, Swing end1, Swing start2, Swing end2)
    {
        double dx1 = end1.X - start1.X;
        double dx2 = end2.X - start2.X;
        if (Math.Abs(dx1) < 1e-9 || Math.Abs(dx2) < 1e-9)
            return double.NaN;

        double slope1 = (end1.Price - start1.Price) / dx1;
        double slope2 = (end2.Price - start2.Price) / dx2;
        double delta = slope1 - slope2;
        if (Math.Abs(delta) < 1e-12)
            return double.NaN;

        return (start2.Price - (slope2 * start2.X) - start1.Price + (slope1 * start1.X)) / delta;
    }

    private static void AddCombination(IReadOnlyList<Swing> swings, string degree, List<Pattern> found)
    {
        TryCombination(swings, degree, found, take: 5, PatternFamily.DoubleZigzag, PatternFamily.DoubleThree);
        TryOpenLast(swings, degree, found, 6, PatternFamily.DoubleZigzag, PatternFamily.DoubleThree);
        TryOpenLast(swings, degree, found, 7, PatternFamily.DoubleZigzag, PatternFamily.DoubleThree);
        TryCombination(swings, degree, found, take: 9, PatternFamily.TripleZigzag, PatternFamily.TripleThree);
        TryOpenLast(swings, degree, found, 10, PatternFamily.TripleZigzag, PatternFamily.TripleThree);
        TryOpenLast(swings, degree, found, 11, PatternFamily.TripleZigzag, PatternFamily.TripleThree);
    }

    private static void TryOpenLast(
        IReadOnlyList<Swing> swings,
        string degree,
        List<Pattern> found,
        int take,
        PatternFamily sharp,
        PatternFamily sideways)
    {
        if (swings.Count < take)
            return;

        Swing[] pivots = swings.Skip(swings.Count - take).ToArray();
        if (!Alternates(pivots) || !TryDirection(pivots, out WaveDirection direction))
            return;

        int connector = take is 6 or 7 ? 4 : 8;
        Swing[] first = pivots.Take(4).ToArray();
        IReadOnlyList<Pattern> components = Corrective.Monowaves(direction, first);
        if (components.Count == 0)
            return;

        int sign = PriceMath.Sign(direction);
        if ((pivots[connector].Price - pivots[connector - 1].Price) * sign >= 0)
            return;
        bool xBreaks = components.Any(component => component.Family == PatternFamily.Zigzag)
            && (PassesOrigin(direction, pivots[4].Price, pivots[0].Price)
                || (take >= 10 && PassesOrigin(direction, pivots[8].Price, pivots[0].Price)));
        if (take is 7 or 11 && PassesOrigin(direction, pivots[^1].Price, pivots[connector].Price))
            return;
        if (take >= 10)
        {
            Swing[] second = pivots.Skip(4).Take(4).ToArray();
            if (!TryDirection(second, out WaveDirection secondDirection) || secondDirection != direction)
                return;
            if (Corrective.Monowaves(direction, second).Count == 0)
                return;
        }

        // The unfinished last leg travels with the combination.
        if ((pivots[^1].Price - pivots[connector].Price) * sign <= 0 && take is 6 or 10)
            return;

        IReadOnlyList<Pattern>? later = take >= 10
            ? Corrective.Monowaves(direction, pivots.Skip(4).Take(4).ToArray())
            : null;
        bool yBeyond = take < 10 || (pivots[7].Price - pivots[3].Price) * sign > 0;
        AddCombinationFamilies(
            found,
            components,
            later,
            xBreaks || !yBeyond ? sideways : sharp,
            sideways,
            direction,
            degree,
            pivots,
            PatternPhase.WaveC,
            "Combination phase has an unfinished last leg.",
            allowSharp: !xBreaks && yBeyond);
    }

    private static void AddCombinationFamilies(
        List<Pattern> found,
        IReadOnlyList<Pattern> first,
        IReadOnlyList<Pattern>? second,
        PatternFamily sharp,
        PatternFamily sideways,
        WaveDirection direction,
        string degree,
        Swing[] pivots,
        PatternPhase phase,
        string detail,
        bool allowSharp = true)
    {
        bool firstZigzag = first.Any(component => component.Family == PatternFamily.Zigzag);
        bool firstFlat = first.Any(component => component.Family != PatternFamily.Zigzag);
        bool secondZigzag = second is null || second.Any(component => component.Family == PatternFamily.Zigzag);
        bool secondFlat = second is not null && second.Any(component => component.Family != PatternFamily.Zigzag);
        if (allowSharp && firstZigzag && secondZigzag && !secondFlat)
            found.Add(Make(sharp, direction, degree, pivots, phase, detail));
        if (firstFlat || secondFlat)
            found.Add(Make(sideways, direction, degree, pivots, phase, detail));
    }

    private static void TryCombination(
        IReadOnlyList<Swing> swings,
        string degree,
        List<Pattern> found,
        int take,
        PatternFamily sharp,
        PatternFamily sideways)
    {
        if (swings.Count < take)
            return;

        Swing[] pivots = swings.Skip(swings.Count - take).ToArray();
        if (!Alternates(pivots) || !TryDirection(pivots, out WaveDirection direction))
            return;

        Swing[] first = pivots.Take(4).ToArray();
        IReadOnlyList<Pattern> components = Corrective.Monowaves(direction, first);
        if (components.Count == 0)
            return;

        int sign = PriceMath.Sign(direction);
        if ((pivots[4].Price - first[^1].Price) * sign >= 0)
            return;
        if (components.Any(component => component.Family == PatternFamily.Zigzag) && PassesOrigin(direction, pivots[4].Price, pivots[0].Price))
            return;

        IReadOnlyList<Pattern>? secondPatterns = null;
        if (take == 9)
        {
            Swing[] second = pivots.Skip(4).Take(4).ToArray();
            if (!TryDirection(second, out WaveDirection secondDirection) || secondDirection != direction)
                return;
            secondPatterns = Corrective.Monowaves(direction, second);
            if (secondPatterns.Count == 0)
                return;
            if ((pivots[8].Price - second[^1].Price) * sign >= 0)
                return;
            if (secondPatterns.Any(component => component.Family == PatternFamily.Zigzag) && PassesOrigin(direction, pivots[8].Price, pivots[0].Price))
                return;
        }

        bool yBeyond = take < 9 || (pivots[7].Price - pivots[3].Price) * sign > 0;
        AddCombinationFamilies(found, components, secondPatterns, sharp, sideways, direction, degree, pivots, PatternPhase.Connector, "Combination phase is waiting for the next leg.", allowSharp: yBeyond);
    }

    private static Swing[] DevelopingEnd(IReadOnlyList<Swing> pivots)
    {
        Swing[] copy = pivots.ToArray();
        Swing last = copy[^1];
        copy[^1] = new Swing(last.Sequence, last.BarIndex, last.TimeUtc, last.Price, last.Kind, true);
        return copy;
    }

    private static Pattern? AttachChildren(Pattern phase, IReadOnlyList<Pattern> nested, bool needGrandchildren)
    {
        if (phase.Family is PatternFamily.DoubleZigzag or PatternFamily.TripleZigzag or PatternFamily.DoubleThree or PatternFamily.TripleThree)
        {
            Pattern? wave = nested.FirstOrDefault(candidate =>
                (!needGrandchildren || candidate.Children.Count > 0)
                && candidate.Origin.BarIndex == phase.Origin.BarIndex
                && phase.Pivots.Count > 3
                && candidate.End.BarIndex == phase.Pivots[3].BarIndex);
            return wave is null ? null : phase with { Children = [wave] };
        }

        if (phase.Pivots.Count < 3)
            return null;

        var children = new List<Pattern>();
        for (int i = 0; i < phase.Pivots.Count - 2; i++)
        {
            Swing start = phase.Pivots[i];
            Swing end = phase.Pivots[i + 1];
            Pattern? child = nested.FirstOrDefault(candidate =>
                (!needGrandchildren || candidate.Children.Count > 0)
                && candidate.Origin.BarIndex == start.BarIndex
                && candidate.End.BarIndex == end.BarIndex
                && Math.Abs(candidate.Origin.Price - start.Price) <= PriceMath.Epsilon(start.Price)
                && Math.Abs(candidate.End.Price - end.Price) <= PriceMath.Epsilon(end.Price));
            if (child is null)
                return null;
            children.Add(child);
        }

        return phase with { Children = children };
    }

    private static bool BoundariesHold(PatternFamily family, IReadOnlyList<Swing> pivots)
    {
        double apex = Apex(pivots[1], pivots[3], pivots[2], pivots[4]);
        if (!double.IsFinite(apex))
            return false;
        if (family == PatternFamily.ContractingDiagonal)
            return apex > Math.Max(pivots[3].X, pivots[4].X);
        if (family == PatternFamily.ExpandingDiagonal)
            return apex < Math.Min(pivots[1].X, pivots[2].X);
        return false;
    }

    private static double Apex(Swing start1, Swing end1, Swing start2, Swing end2)
    {
        double dx1 = end1.X - start1.X;
        double dx2 = end2.X - start2.X;
        if (Math.Abs(dx1) < 1e-9 || Math.Abs(dx2) < 1e-9)
            return double.NaN;

        double slope1 = (end1.Price - start1.Price) / dx1;
        double slope2 = (end2.Price - start2.Price) / dx2;
        double delta = slope1 - slope2;
        if (Math.Abs(delta) < 1e-12)
            return double.NaN;

        return (start2.Price - (slope2 * start2.X) - start1.Price + (slope1 * start1.X)) / delta;
    }

    private static Pattern Make(
        PatternFamily family,
        WaveDirection direction,
        string degree,
        IReadOnlyList<Swing> pivots,
        PatternPhase phase,
        string detail)
    {
        Swing[] copy = DevelopingEnd(pivots);
        return new Pattern(
            family,
            direction,
            degree,
            copy,
            [],
            phase,
            PivotStatus.Developing,
            false,
            1,
            1,
            double.NaN,
            "",
            [new RuleCheck(detail, true, true, detail)],
            [],
            []);
    }

    private static bool Alternates(IReadOnlyList<Swing> pivots)
    {
        for (int i = 1; i < pivots.Count; i++)
        {
            if (pivots[i].Kind == pivots[i - 1].Kind || pivots[i].Sequence <= pivots[i - 1].Sequence)
                return false;
        }

        return true;
    }

    private static bool TryDirection(IReadOnlyList<Swing> pivots, out WaveDirection direction)
    {
        direction = WaveDirection.Bullish;
        if (pivots.Count < 2)
            return false;
        if (pivots[1].Price > pivots[0].Price)
        {
            direction = WaveDirection.Bullish;
            return true;
        }

        if (pivots[1].Price < pivots[0].Price)
        {
            direction = WaveDirection.Bearish;
            return true;
        }

        return false;
    }

    private static bool LegsFollow(IReadOnlyList<Swing> pivots, WaveDirection direction)
    {
        int sign = PriceMath.Sign(direction);
        for (int i = 1; i < pivots.Count; i++)
        {
            int leg = i % 2 == 1 ? sign : -sign;
            if ((pivots[i].Price - pivots[i - 1].Price) * leg <= 0)
                return false;
        }

        return true;
    }

    private static bool HoldsOrigin(double wave2, double origin, int sign) =>
        sign > 0 ? PriceMath.Greater(wave2, origin) : PriceMath.Less(wave2, origin);

    private static bool Exceeds(double later, double earlier, int sign) =>
        sign > 0 ? PriceMath.Greater(later, earlier) : PriceMath.Less(later, earlier);

    private static bool WickHolds(IReadOnlyList<Bar> bars, WaveDirection direction, Swing wave1, Swing wave3, Swing wave4)
    {
        double extreme = direction == WaveDirection.Bullish ? double.PositiveInfinity : double.NegativeInfinity;
        for (int i = BarSpan.LowerBound(bars, wave3.BarIndex + 1); i < bars.Count && bars[i].Index <= wave4.BarIndex; i++)
        {
            Bar bar = bars[i];
            extreme = direction == WaveDirection.Bullish ? Math.Min(extreme, bar.Low) : Math.Max(extreme, bar.High);
        }

        if (double.IsInfinity(extreme))
            return true;

        return direction == WaveDirection.Bullish
            ? extreme > wave1.Price + PriceMath.Epsilon(wave1.Price)
            : extreme < wave1.Price - PriceMath.Epsilon(wave1.Price);
    }

    private static bool OriginHolds(IReadOnlyList<Bar> bars, WaveDirection direction, IReadOnlyList<Swing> pivots)
    {
        int from = pivots[1].BarIndex + 1;
        int to = pivots[^1].BarIndex;
        double origin = pivots[0].Price;
        for (int i = BarSpan.LowerBound(bars, from); i < bars.Count && bars[i].Index <= to; i++)
        {
            Bar bar = bars[i];
            if (direction == WaveDirection.Bullish && bar.Low <= origin + PriceMath.Epsilon(origin))
                return false;
            if (direction == WaveDirection.Bearish && bar.High >= origin - PriceMath.Epsilon(origin))
                return false;
        }

        return true;
    }
}
