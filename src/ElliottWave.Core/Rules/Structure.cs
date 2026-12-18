namespace ElliottWave;

/// <summary>
/// Which child family a parent leg may hold, and whether that child stays inside the parent.
/// Impulse wave 2 consults <see cref="PatternPositions"/> and does not grow a private exception.
/// </summary>
public static class Structure
{
    public static bool Allows(PatternFamily parent, WaveSlot slot, Pattern child) =>
        Allows(parent, slot, child, DiagonalStyle.Unassigned);

    public static bool Allows(PatternFamily parent, WaveSlot slot, Pattern child, DiagonalStyle style)
    {
        if (child.Phase != PatternPhase.Complete)
            return false;

        if (IsDiagonal(parent))
            return DiagonalLeg(style, slot, child);

        if (IsCombination(parent))
            return CombinationLeg(slot, child);

        if (IsTriangle(parent))
            return TriangleLeg(slot, child);

        if (parent == PatternFamily.Impulse)
            return ImpulseLeg(slot, child);

        if (parent == PatternFamily.Zigzag)
            return ZigzagLeg(slot, child);

        if (IsFlat(parent))
            return FlatLeg(slot, child);

        return false;
    }

    public static DiagonalStyle Label(IReadOnlyList<Pattern> legs)
    {
        if (legs.Count == 0)
            return DiagonalStyle.Ending;

        if (legs.Count == 5 && legs.All(leg => leg.Family == PatternFamily.Zigzag))
            return DiagonalStyle.Ending;

        if (legs.Count == 5 && (IsFiveThreeFive(legs) || IsThreeThreeThree(legs)))
            return DiagonalStyle.Leading;

        return DiagonalStyle.Unassigned;
    }

    public static bool MayPassOrigin(Pattern child)
    {
        if (child.Family is PatternFamily.ExpandedFlat or PatternFamily.RunningFlat)
            return true;

        if (IsTriangle(child.Family) && child.Running)
            return true;

        if (IsCombination(child.Family))
            return child.Children.Any(MayPassOrigin);

        return false;
    }

    public static bool Contained(
        WaveDirection parentDirection,
        double parentOrigin,
        Swing legStart,
        Swing legEnd,
        Pattern child,
        Func<Swing, int> indexOf)
    {
        int start = indexOf(legStart);
        int end = indexOf(legEnd);
        if (start < 0 || end < start)
            return false;

        for (int i = 0; i < child.Pivots.Count; i++)
        {
            Swing pivot = child.Pivots[i];
            int index = indexOf(pivot);
            if (index < start || index > end)
                return false;

            bool beyondOrigin = parentDirection == WaveDirection.Bullish
                ? PriceMath.Less(pivot.Price, parentOrigin)
                : PriceMath.Greater(pivot.Price, parentOrigin);
            if (!beyondOrigin)
                continue;

            if (BeyondOriginAllowed(child, i))
                continue;

            return false;
        }

        return child.Origin.TimeUtc >= legStart.TimeUtc && child.End.TimeUtc <= legEnd.TimeUtc;
    }

    private static bool ImpulseLeg(WaveSlot slot, Pattern child) => slot switch
    {
        WaveSlot.Wave1 => IsLeadingMotive(child),
        WaveSlot.Wave3 => child.Family == PatternFamily.Impulse,
        WaveSlot.Wave5 => IsEndingMotive(child),
        WaveSlot.Wave2 or WaveSlot.Wave4 => IsCorrective(child)
            && (!IsTriangle(child.Family) || PatternPositions.TriangleAllowed(slot)),
        _ => false,
    };

    private static bool ZigzagLeg(WaveSlot slot, Pattern child) => slot switch
    {
        WaveSlot.WaveA => IsLeadingMotive(child),
        WaveSlot.WaveB => IsCorrective(child) && (!IsTriangle(child.Family) || PatternPositions.TriangleAllowed(slot)),
        WaveSlot.WaveC => IsEndingMotive(child),
        _ => false,
    };

    private static bool FlatLeg(WaveSlot slot, Pattern child) => slot switch
    {
        WaveSlot.WaveA => IsCorrective(child) && !IsTriangle(child.Family),
        WaveSlot.WaveB => IsCorrective(child) && (!IsTriangle(child.Family) || PatternPositions.TriangleAllowed(slot)),
        WaveSlot.WaveC => IsEndingMotive(child),
        _ => false,
    };

    private static bool TriangleLeg(WaveSlot slot, Pattern child)
    {
        if (!IsCorrective(child))
            return false;

        if (IsTriangle(child.Family))
            return slot == WaveSlot.WaveE && PatternPositions.TriangleAllowed(slot);

        return slot is WaveSlot.WaveA or WaveSlot.WaveB or WaveSlot.WaveC or WaveSlot.WaveD or WaveSlot.WaveE;
    }

    private static bool CombinationLeg(WaveSlot slot, Pattern child)
    {
        if (!IsCorrective(child))
            return false;

        if (IsTriangle(child.Family))
            return slot is WaveSlot.LastActionary or WaveSlot.FinalX && PatternPositions.TriangleAllowed(slot);

        return slot is WaveSlot.WaveA or WaveSlot.LastActionary or WaveSlot.FinalX;
    }

    private static bool DiagonalLeg(DiagonalStyle style, WaveSlot slot, Pattern child)
    {
        int number = Number(slot);
        if (number == 0)
            return false;

        if (style == DiagonalStyle.Ending)
            return child.Family == PatternFamily.Zigzag;

        if (style != DiagonalStyle.Leading)
            return false;

        if (IsDiagonal(child.Family))
        {
            return child.Style switch
            {
                DiagonalStyle.Leading => PatternPositions.LeadingDiagonalAllowed(slot),
                DiagonalStyle.Ending => PatternPositions.EndingDiagonalAllowed(slot),
                _ => false,
            };
        }

        bool actionary = number is 1 or 3 or 5;
        if (IsCorrective(child) && (!IsTriangle(child.Family) || PatternPositions.TriangleAllowed(slot)))
            return true;

        return actionary && child.Family == PatternFamily.Impulse;
    }

    private static bool IsFiveThreeFive(IReadOnlyList<Pattern> legs) =>
        IsMotive(legs[0]) && IsCorrective(legs[1]) && IsMotive(legs[2]) && IsCorrective(legs[3]) && IsMotive(legs[4]);

    private static bool IsThreeThreeThree(IReadOnlyList<Pattern> legs) =>
        legs.All(IsCorrective);

    private static bool IsLeadingMotive(Pattern child) =>
        child.Family == PatternFamily.Impulse
        || (IsDiagonal(child.Family) && child.Style == DiagonalStyle.Leading);

    private static bool IsEndingMotive(Pattern child) =>
        child.Family == PatternFamily.Impulse
        || (IsDiagonal(child.Family) && child.Style == DiagonalStyle.Ending);

    private static bool IsMotive(Pattern child) =>
        child.Family == PatternFamily.Impulse || IsDiagonal(child.Family);

    private static bool IsCorrective(Pattern child) => !IsMotive(child);

    private static bool BeyondOriginAllowed(Pattern child, int pivotIndex)
    {
        if (IsConnector(child, pivotIndex) && MayPassOrigin(child))
            return true;

        if (!IsCombination(child.Family))
            return false;

        int offset = 0;
        foreach (Pattern component in child.Children)
        {
            int local = pivotIndex - offset;
            if (local >= 0 && local < component.Pivots.Count)
                return BeyondOriginAllowed(component, local);

            offset += component.Pivots.Count;
        }

        return false;
    }

    private static bool IsConnector(Pattern child, int pivotIndex) =>
        pivotIndex == 2 && (child.Family == PatternFamily.Zigzag || IsFlat(child.Family) || IsTriangle(child.Family));

    private static int Number(WaveSlot slot) => slot switch
    {
        WaveSlot.Wave1 or WaveSlot.WaveA => 1,
        WaveSlot.Wave2 or WaveSlot.WaveB => 2,
        WaveSlot.Wave3 or WaveSlot.WaveC => 3,
        WaveSlot.Wave4 or WaveSlot.WaveD => 4,
        WaveSlot.Wave5 or WaveSlot.WaveE => 5,
        _ => 0,
    };

    internal static bool IsDiagonal(PatternFamily family) =>
        family is PatternFamily.ContractingDiagonal or PatternFamily.ExpandingDiagonal;

    internal static bool IsTriangle(PatternFamily family) =>
        family is PatternFamily.ContractingTriangle
            or PatternFamily.BarrierTriangle
            or PatternFamily.ExpandingTriangle;

    internal static bool IsFlat(PatternFamily family) =>
        family is PatternFamily.RegularFlat or PatternFamily.ExpandedFlat or PatternFamily.RunningFlat;

    internal static bool IsCombination(PatternFamily family) =>
        family is PatternFamily.DoubleZigzag
            or PatternFamily.TripleZigzag
            or PatternFamily.DoubleThree
            or PatternFamily.TripleThree;
}
