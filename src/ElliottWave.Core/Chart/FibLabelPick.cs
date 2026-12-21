namespace ElliottWave;

/// <summary>
/// Chooses which fib labels to paint when their rectangles overlap.
/// </summary>
public static class FibLabelPick
{
    public static bool[] Keep(
        IReadOnlyList<LabelBox> boxes,
        IReadOnlyList<bool> emphasized,
        IReadOnlyList<double> distance,
        IReadOnlyList<int> order)
    {
        int count = boxes.Count;
        var keep = new bool[count];
        var seen = new bool[count];
        for (int i = 0; i < count; i++)
        {
            if (seen[i])
                continue;

            var group = new List<int>();
            var pending = new Stack<int>();
            pending.Push(i);
            seen[i] = true;
            while (pending.Count > 0)
            {
                int current = pending.Pop();
                group.Add(current);
                for (int other = 0; other < count; other++)
                {
                    if (seen[other] || !Overlaps(boxes[current], boxes[other]))
                        continue;
                    seen[other] = true;
                    pending.Push(other);
                }
            }

            int winner = group[0];
            foreach (int candidate in group)
            {
                if (Better(candidate, winner, emphasized, distance, order))
                    winner = candidate;
            }

            keep[winner] = true;
        }

        return keep;
    }

    public static bool Overlaps(LabelBox left, LabelBox right) =>
        left.X <= right.Right && right.X <= left.Right && left.Y <= right.Bottom && right.Y <= left.Bottom;

    private static bool Better(
        int candidate,
        int winner,
        IReadOnlyList<bool> emphasized,
        IReadOnlyList<double> distance,
        IReadOnlyList<int> order)
    {
        if (emphasized[candidate] != emphasized[winner])
            return emphasized[candidate];
        double candidateDistance = double.IsFinite(distance[candidate]) ? distance[candidate] : double.PositiveInfinity;
        double winnerDistance = double.IsFinite(distance[winner]) ? distance[winner] : double.PositiveInfinity;
        if (candidateDistance != winnerDistance)
            return candidateDistance < winnerDistance;
        return order[candidate] < order[winner];
    }
}
