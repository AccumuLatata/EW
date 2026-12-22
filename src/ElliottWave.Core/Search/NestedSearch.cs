namespace ElliottWave;

/// <summary>
/// Builds a count whose legs are themselves counts, down to the depth cap.
/// Depth 1 is the monowave scan. Each deeper level keeps eight patterns per span.
/// </summary>
public static class NestedSearch
{
    public const int BeamWidth = 8;
    public const string SwingCapNotice = "Swing cap was hit.";

    private static readonly WaveSlot[] MotiveSlots =
        [WaveSlot.Wave1, WaveSlot.Wave2, WaveSlot.Wave3, WaveSlot.Wave4, WaveSlot.Wave5];

    private static readonly WaveSlot[] CorrectiveSlots =
        [WaveSlot.WaveA, WaveSlot.WaveB, WaveSlot.WaveC];

    private static readonly WaveSlot[] TriangleSlots =
        [WaveSlot.WaveA, WaveSlot.WaveB, WaveSlot.WaveC, WaveSlot.WaveD, WaveSlot.WaveE];

    public static List<Pattern> Complete(
        IReadOnlyList<Bar> bars,
        IReadOnlyList<Swing> swings,
        List<Pattern> found,
        int depth,
        string anchor,
        HashSet<int>? majorEndpointBars = null)
    {
        depth = Math.Clamp(depth, 1, Degree.MaxDepth);
        anchor = Degree.Normalize(anchor);
        if (found.Count == 0)
            return found;

        if (depth == 1)
        {
            List<Pattern> decorated = found.Select(pattern => Decorate(pattern, anchor, stepChildren: true)).ToList();
            return PatternRank.TakeBest(WithoutIllegalCombinations(decorated, found), BeamWidth);
        }

        Dictionary<int, int> indexOf = Indexes(swings);
        string bottom = Degree.Lower(anchor, depth - 1);
        List<Pattern> pool = WithoutIllegalCombinations(
            found.Select(pattern => Decorate(pattern, bottom, stepChildren: true)).ToList(),
            found);
        if (swings.Count >= 48 && pool.Count > 80)
            pool = BestFromStart(pool, 1);
        var built = new List<Pattern>();
        for (int level = 2; level <= depth; level++)
        {
            string degree = Degree.Lower(anchor, depth - level);
            if (majorEndpointBars is not null && level == depth)
            {
                pool = pool
                    .Where(pattern => majorEndpointBars.Contains(pattern.Origin.BarIndex) && majorEndpointBars.Contains(pattern.End.BarIndex))
                    .ToList();
            }

            var assembled = new List<Pattern>();
            assembled.AddRange(Impulses(bars, indexOf, pool, degree));
            assembled.AddRange(Correctives(indexOf, pool, degree, PatternFamily.Zigzag));
            assembled.AddRange(Correctives(indexOf, pool, degree, PatternFamily.RegularFlat));
            assembled.AddRange(Triangles(indexOf, pool, degree));
            assembled.AddRange(Diagonals(indexOf, pool, degree));
            assembled.AddRange(Promote(found, pool, degree));
            List<Pattern> kept = PatternRank.TakeBest(assembled, BeamWidth);
            if (kept.Count == 0)
                break;

            if (swings.Count >= 48 && kept.Count > 80)
                kept = BestFromStart(kept, 1);
            built = kept;
            pool = kept;
        }

        if (majorEndpointBars is not null)
        {
            built = built
                .Where(pattern => pattern.Degree != anchor || TopEndpointsAreMajor(pattern, majorEndpointBars))
                .ToList();
        }

        return built;
    }

    private static Pattern Decorate(Pattern pattern, string degree, bool stepChildren)
    {
        DiagonalStyle style = Structure.IsDiagonal(pattern.Family) && pattern.Style == DiagonalStyle.Unassigned
            ? DiagonalStyle.Ending
            : pattern.Style;
        string childDegree = stepChildren ? Degree.Child(degree) : degree;
        IReadOnlyList<Pattern> children = pattern.Children.Count == 0
            ? pattern.Children
            : pattern.Children.Select(child => Decorate(child, childDegree, stepChildren)).ToArray();
        return pattern with { Degree = degree, Style = style, Children = children };
    }

    private static IEnumerable<Pattern> Promote(List<Pattern> found, List<Pattern> pool, string degree)
    {
        Dictionary<(int Start, int End), List<Pattern>> spans = Spans(pool, found);
        Dictionary<(PatternFamily Family, WaveDirection Direction, string Pivots), Pattern> byPivots = IndexPivots(pool);
        foreach (Pattern combo in found)
        {
            if (!Structure.IsCombination(combo.Family) || combo.Children.Count == 0)
                continue;

            var mapped = new Pattern[combo.Children.Count];
            bool matched = true;
            for (int i = 0; i < combo.Children.Count; i++)
            {
                Pattern? child = byPivots.TryGetValue(PivotKey(combo.Children[i]), out Pattern? foundChild) ? foundChild : null;
                WaveSlot slot = i == combo.Children.Count - 1 ? WaveSlot.LastActionary : WaveSlot.WaveA;
                if (child is null || !Structure.Allows(combo.Family, slot, child))
                {
                    matched = false;
                    break;
                }

                mapped[i] = child;
            }

            if (matched && ConnectorsAllowed(combo.Family, mapped, spans))
                yield return combo with { Degree = degree, Children = mapped };
        }
    }

    private static List<Pattern> WithoutIllegalCombinations(List<Pattern> patterns, List<Pattern> found)
    {
        Dictionary<(int Start, int End), List<Pattern>> spans = Spans(patterns, found);
        return patterns
            .Where(pattern => !Structure.IsCombination(pattern.Family)
                || pattern.Children.Count == 0
                || ConnectorsAllowed(pattern.Family, pattern.Children.ToArray(), spans))
            .ToList();
    }

    private static Dictionary<(PatternFamily Family, WaveDirection Direction, string Pivots), Pattern> IndexPivots(List<Pattern> pool)
    {
        var byPivots = new Dictionary<(PatternFamily Family, WaveDirection Direction, string Pivots), Pattern>();
        foreach (Pattern pattern in pool)
        {
            var key = PivotKey(pattern);
            if (!byPivots.ContainsKey(key))
                byPivots[key] = pattern;
        }

        return byPivots;
    }

    private static (PatternFamily Family, WaveDirection Direction, string Pivots) PivotKey(Pattern pattern)
    {
        var bars = new int[pattern.Pivots.Count];
        for (int i = 0; i < bars.Length; i++)
            bars[i] = pattern.Pivots[i].BarIndex;
        return (pattern.Family, pattern.Direction, string.Join(",", bars));
    }

    private static Dictionary<(int Start, int End), List<Pattern>> Spans(List<Pattern> pool, List<Pattern> found)
    {
        var spans = new Dictionary<(int Start, int End), List<Pattern>>();
        AddSpans(spans, pool);
        AddSpans(spans, found);
        return spans;
    }

    private static void AddSpans(Dictionary<(int Start, int End), List<Pattern>> spans, List<Pattern> patterns)
    {
        foreach (Pattern pattern in patterns)
        {
            var key = (pattern.Origin.Sequence, pattern.End.Sequence);
            if (!spans.TryGetValue(key, out List<Pattern>? list))
            {
                list = [];
                spans[key] = list;
            }

            list.Add(pattern);
        }
    }

    private static bool ConnectorsAllowed(
        PatternFamily family,
        Pattern[] actionary,
        Dictionary<(int Start, int End), List<Pattern>> spans)
    {
        for (int i = 0; i < actionary.Length - 1; i++)
        {
            Pattern left = actionary[i];
            Pattern right = actionary[i + 1];
            if (!spans.TryGetValue((left.End.Sequence, right.Origin.Sequence), out List<Pattern>? patterns))
                continue;

            WaveSlot slot = i == actionary.Length - 2 ? WaveSlot.FinalX : WaveSlot.WaveA;
            bool any = false;
            bool allowed = false;
            foreach (Pattern pattern in patterns)
            {
                if (pattern.Direction == left.Direction)
                    continue;

                any = true;
                bool fits = Structure.Allows(family, slot, pattern);
                if (fits && slot == WaveSlot.FinalX)
                    fits = PatternPositions.CombinationAllows(actionary, pattern);
                if (fits)
                    allowed = true;
            }

            if (any && !allowed)
                return false;
        }

        return true;
    }

    private static List<Pattern> Impulses(
        IReadOnlyList<Bar> bars,
        Dictionary<int, int> indexOf,
        List<Pattern> pool,
        string degree) =>
        Chain(
            indexOf,
            pool,
            MotiveSlots,
            (slot, child) => Structure.Allows(PatternFamily.Impulse, slot, child),
            node =>
            {
                if (!HoldsImpulsePrefix(node))
                    return [];

                Pattern? shape = ImpulseScanner.Accept(bars, node.Direction, Endpoints(node));
                if (shape is null || !LegsAllowed(PatternFamily.Impulse, MotiveSlots, node, DiagonalStyle.Unassigned) || !Wave4InteriorHolds(node))
                    return [];

                return [shape with { Degree = degree, Children = Copy(node) }];
            },
            impulsePrefix: true);

    private static List<Pattern> Correctives(
        Dictionary<int, int> indexOf,
        List<Pattern> pool,
        string degree,
        PatternFamily family) =>
        Chain(
            indexOf,
            pool,
            CorrectiveSlots,
            (slot, child) => Structure.Allows(family, slot, child),
            node =>
            {
                var built = new List<Pattern>();
                foreach (Pattern shape in Corrective.Monowaves(node.Direction, Endpoints(node)))
                {
                    if (family == PatternFamily.Zigzag && shape.Family != PatternFamily.Zigzag)
                        continue;
                    if (family != PatternFamily.Zigzag && !Structure.IsFlat(shape.Family))
                        continue;
                    if (!LegsAllowed(shape.Family, CorrectiveSlots, node, DiagonalStyle.Unassigned))
                        continue;

                    built.Add(shape with { Degree = degree, Children = Copy(node) });
                }

                return built;
            },
            impulsePrefix: false);

    private static List<Pattern> Triangles(
        Dictionary<int, int> indexOf,
        List<Pattern> pool,
        string degree) =>
        Chain(
            indexOf,
            pool,
            TriangleSlots,
            (slot, child) => Structure.Allows(PatternFamily.ContractingTriangle, slot, child),
            node =>
            {
                Pattern? shape = Triangle.Classify(node.Direction, Endpoints(node));
                if (shape is null || !LegsAllowed(shape.Family, TriangleSlots, node, DiagonalStyle.Unassigned))
                    return [];

                return [shape with { Degree = degree, Children = Copy(node) }];
            },
            impulsePrefix: false);

    private static List<Pattern> Diagonals(
        Dictionary<int, int> indexOf,
        List<Pattern> pool,
        string degree) =>
        Chain(
            indexOf,
            pool,
            MotiveSlots,
            LooseDiagonal,
            node =>
            {
                DiagonalStyle style = Structure.Label(Copy(node));
                if (style == DiagonalStyle.Unassigned)
                    return [];

                Pattern? shape = Diagonal.Classify(node.Direction, Endpoints(node));
                if (shape is null || !LegsAllowed(shape.Family, MotiveSlots, node, style) || !DiagonalWave2Holds(node))
                    return [];

                return [shape with { Degree = degree, Children = Copy(node), Style = style }];
            },
            impulsePrefix: false);

    private static bool LooseDiagonal(WaveSlot slot, Pattern child)
    {
        int number = slot switch
        {
            WaveSlot.Wave1 => 1,
            WaveSlot.Wave2 => 2,
            WaveSlot.Wave3 => 3,
            WaveSlot.Wave4 => 4,
            WaveSlot.Wave5 => 5,
            _ => 0,
        };
        if (number == 0)
            return false;
        if (Structure.IsTriangle(child.Family))
            return number == 4;
        if (number is 2 or 4)
            return child.Family != PatternFamily.Impulse && !Structure.IsDiagonal(child.Family);
        return child.Family == PatternFamily.Impulse
            || child.Family == PatternFamily.Zigzag
            || Structure.IsFlat(child.Family)
            || Structure.IsDiagonal(child.Family);
    }

    private static List<Pattern> Chain(
        Dictionary<int, int> indexOf,
        List<Pattern> pool,
        WaveSlot[] slots,
        Func<WaveSlot, Pattern, bool> allow,
        Func<Node, List<Pattern>> finish,
        bool impulsePrefix)
    {
        Dictionary<int, List<Pattern>> byStart = ByStart(pool, indexOf);
        var stage = new Dictionary<(int Origin, int At), List<Node>>();
        foreach (Pattern first in pool)
        {
            if (!allow(slots[0], first))
                continue;

            int start = At(indexOf, first.Origin);
            int end = At(indexOf, first.End);
            if (start < 0 || end <= start)
                continue;

            Add(stage, (start, end), new Node(first, start, end));
        }

        for (int leg = 1; leg < slots.Length; leg++)
        {
            var next = new Dictionary<(int Origin, int At), List<Node>>();
            foreach (List<Node> partials in stage.Values)
            {
                foreach (Node partial in partials)
                {
                    if (!byStart.TryGetValue(partial.At, out List<Pattern>? following))
                        continue;

                    foreach (Pattern child in following)
                    {
                        bool sameDirection = child.Direction == partial.Direction;
                        if (leg % 2 == 1 ? sameDirection : !sameDirection)
                            continue;
                        if (!allow(slots[leg], child))
                            continue;

                        int end = At(indexOf, child.End);
                        if (end <= partial.At)
                            continue;

                        Node extended = partial.Extend(child, end);
                        if (impulsePrefix && !HoldsImpulsePrefix(extended))
                            continue;
                        if (!Contained(indexOf, extended))
                            continue;

                        Add(next, (partial.Origin, end), extended);
                    }
                }
            }

            stage = next;
            if (stage.Count == 0)
                return [];
        }

        var built = new List<Pattern>();
        foreach (List<Node> partials in stage.Values)
        {
            foreach (Node done in partials)
                built.AddRange(finish(done));
        }

        return built;
    }

    private static bool Contained(Dictionary<int, int> indexOf, Node node)
    {
        double origin = node.Legs[0].Origin.Price;
        for (int i = 0; i < node.Count; i++)
        {
            Pattern child = node.Legs[i];
            if (!Structure.Contained(node.Direction, origin, child.Origin, child.End, child, swing => At(indexOf, swing)))
                return false;
        }

        return true;
    }

    private static bool HoldsImpulsePrefix(Node node)
    {
        double origin = node.Legs[0].Origin.Price;
        double wave1 = node.Legs[0].End.Price;
        for (int i = 1; i < node.Count; i++)
        {
            double end = node.Legs[i].End.Price;
            bool bullish = node.Direction == WaveDirection.Bullish;
            if (i == 1 && (bullish ? !PriceMath.Greater(end, origin) : !PriceMath.Less(end, origin)))
                return false;
            if (i is 2 or 3 && (bullish ? !PriceMath.Greater(end, wave1) : !PriceMath.Less(end, wave1)))
                return false;
        }

        return true;
    }

    private static bool Wave4InteriorHolds(Node node)
    {
        double wave1 = node.Legs[0].End.Price;
        bool bullish = node.Direction == WaveDirection.Bullish;
        return PricesClear(node.Legs[3], price => bullish ? PriceMath.Greater(price, wave1) : PriceMath.Less(price, wave1));
    }

    private static bool DiagonalWave2Holds(Node node)
    {
        double origin = node.Legs[0].Origin.Price;
        bool bullish = node.Direction == WaveDirection.Bullish;
        return PricesClear(node.Legs[1], price => bullish ? PriceMath.Greater(price, origin) : PriceMath.Less(price, origin));
    }

    private static bool PricesClear(Pattern pattern, Func<double, bool> clear)
    {
        foreach (Swing pivot in pattern.Pivots)
        {
            if (!clear(pivot.Price))
                return false;
        }

        foreach (Pattern child in pattern.Children)
        {
            if (!PricesClear(child, clear))
                return false;
        }

        return true;
    }

    private static bool LegsAllowed(PatternFamily family, WaveSlot[] slots, Node node, DiagonalStyle style)
    {
        for (int i = 0; i < node.Count; i++)
        {
            if (!Structure.Allows(family, slots[i], node.Legs[i], style))
                return false;
        }

        return true;
    }

    private static Swing[] Endpoints(Node node)
    {
        var pivots = new Swing[node.Count + 1];
        pivots[0] = node.Legs[0].Origin;
        for (int i = 0; i < node.Count; i++)
            pivots[i + 1] = node.Legs[i].End;
        return pivots;
    }

    private static Pattern[] Copy(Node node)
    {
        var children = new Pattern[node.Count];
        Array.Copy(node.Legs, children, node.Count);
        return children;
    }

    private static List<Pattern> BestFromStart(List<Pattern> patterns, int width) =>
        patterns
            .GroupBy(pattern => (pattern.Origin.Sequence, pattern.Family))
            .SelectMany(group => group
                .OrderByDescending(PatternRank.RankingScore)
                .ThenByDescending(pattern => pattern.End.BarIndex)
                .Take(width))
            .ToList();

    private static Dictionary<int, List<Pattern>> ByStart(List<Pattern> pool, Dictionary<int, int> indexOf)
    {
        var byStart = new Dictionary<int, List<Pattern>>();
        foreach (Pattern pattern in pool)
        {
            int start = At(indexOf, pattern.Origin);
            if (start < 0 || At(indexOf, pattern.End) <= start)
                continue;

            if (!byStart.TryGetValue(start, out List<Pattern>? list))
            {
                list = [];
                byStart[start] = list;
            }

            list.Add(pattern);
        }

        return byStart;
    }

    private static void Add(Dictionary<(int Origin, int At), List<Node>> stage, (int Origin, int At) key, Node node)
    {
        if (!stage.TryGetValue(key, out List<Node>? list))
        {
            list = new List<Node>(BeamWidth);
            stage[key] = list;
        }

        int index = list.FindIndex(existing => existing.Score < node.Score);
        if (index < 0)
        {
            if (list.Count < BeamWidth)
                list.Add(node);
            return;
        }

        list.Insert(index, node);
        if (list.Count > BeamWidth)
            list.RemoveAt(list.Count - 1);
    }

    public static bool TopEndpointsAreMajor(Pattern pattern, HashSet<int> majorBars)
    {
        if (!majorBars.Contains(pattern.Origin.BarIndex) || !majorBars.Contains(pattern.End.BarIndex))
            return false;
        if (pattern.Children.Count == 0)
            return pattern.Pivots.All(pivot => majorBars.Contains(pivot.BarIndex));
        return pattern.Children.All(child =>
            majorBars.Contains(child.Origin.BarIndex) && majorBars.Contains(child.End.BarIndex));
    }

    private static Dictionary<int, int> Indexes(IReadOnlyList<Swing> swings)
    {
        var indexOf = new Dictionary<int, int>(swings.Count);
        for (int i = 0; i < swings.Count; i++)
            indexOf[swings[i].Sequence] = i;
        return indexOf;
    }

    private static int At(Dictionary<int, int> indexOf, Swing swing) =>
        indexOf.TryGetValue(swing.Sequence, out int index) ? index : -1;

    private sealed class Node
    {
        private readonly Pattern[] legs = new Pattern[5];

        public Node(Pattern first, int origin, int at)
        {
            legs[0] = first;
            Count = 1;
            Origin = origin;
            At = at;
            Score = PatternRank.RankingScore(first);
            Direction = first.Direction;
        }

        private Node(Pattern[] source, int count, Pattern child, int at, double score, WaveDirection direction, int origin)
        {
            Array.Copy(source, legs, count);
            legs[count] = child;
            Count = count + 1;
            Origin = origin;
            At = at;
            Score = score;
            Direction = direction;
        }

        public int Count { get; }

        public int Origin { get; }

        public int At { get; }

        public double Score { get; }

        public WaveDirection Direction { get; }

        public Pattern[] Legs => legs;

        public Node Extend(Pattern child, int at) =>
            new(legs, Count, child, at, Score + PatternRank.RankingScore(child), Direction, Origin);
    }

}
