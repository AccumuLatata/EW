namespace ElliottWave;

public readonly record struct HoverLabel(
    float X,
    float Y,
    float Width,
    float Height,
    string Degree,
    bool Context,
    int Stack,
    int BarIndex,
    string Text = "");

public readonly record struct HoverLine(
    float X1,
    float Y1,
    float X2,
    float Y2,
    string Degree,
    bool Context,
    int Bar2,
    StrokeKind Kind = StrokeKind.Impulse,
    string Name = "");

public readonly record struct HoverHit(bool Label, int Index, string Degree, bool Context, int BarIndex);

/// <summary>
/// Names the painted label or line under a pointer. Coordinates are pixels.
/// </summary>
public static class HoverHitTest
{
    public const float LabelHitPixels = 8f;
    public const float LineHitPixels = 6f;

    public static HoverHit? Find(
        float pointerX,
        float pointerY,
        IReadOnlyList<HoverLabel> labels,
        IReadOnlyList<HoverLine> lines,
        float labelHitPixels = LabelHitPixels,
        float lineHitPixels = LineHitPixels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(lines);

        int labelIndex = -1;
        float labelDistance = float.PositiveInfinity;
        for (int i = 0; i < labels.Count; i++)
        {
            float distance = BoxDistance(pointerX, pointerY, labels[i]);
            if (distance > labelHitPixels)
                continue;
            if (labelIndex < 0 || BeatsLabel(labels[i], distance, labels[labelIndex], labelDistance))
            {
                labelIndex = i;
                labelDistance = distance;
            }
        }

        if (labelIndex >= 0)
        {
            HoverLabel label = labels[labelIndex];
            return new HoverHit(true, labelIndex, label.Degree, label.Context, label.BarIndex);
        }

        int lineIndex = -1;
        float lineDistance = float.PositiveInfinity;
        for (int i = 0; i < lines.Count; i++)
        {
            float distance = SegmentDistance(pointerX, pointerY, lines[i]);
            if (distance > lineHitPixels)
                continue;
            if (lineIndex < 0 || distance < lineDistance || (distance == lineDistance && lines[lineIndex].Context && !lines[i].Context))
            {
                lineIndex = i;
                lineDistance = distance;
            }
        }

        if (lineIndex < 0)
            return null;

        HoverLine line = lines[lineIndex];
        return new HoverHit(false, lineIndex, line.Degree, line.Context, line.Bar2);
    }

    private static bool BeatsLabel(HoverLabel candidate, float candidateDistance, HoverLabel current, float currentDistance)
    {
        if (candidate.Context != current.Context)
            return !candidate.Context;
        int candidateRank = Rank(candidate.Degree);
        int currentRank = Rank(current.Degree);
        if (candidateRank != currentRank)
            return candidateRank > currentRank;
        if (candidate.Stack != current.Stack)
            return candidate.Stack < current.Stack;
        return candidateDistance < currentDistance;
    }

    private static int Rank(string degree)
    {
        int index = Array.IndexOf(Degree.SmallestToLargest, degree);
        return index < 0 ? -1 : index;
    }

    private static float BoxDistance(float x, float y, HoverLabel box)
    {
        float dx = 0f;
        if (x < box.X)
            dx = box.X - x;
        else if (x > box.X + box.Width)
            dx = x - (box.X + box.Width);
        float dy = 0f;
        if (y < box.Y)
            dy = box.Y - y;
        else if (y > box.Y + box.Height)
            dy = y - (box.Y + box.Height);
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }

    private static float SegmentDistance(float x, float y, HoverLine line)
    {
        float dx = line.X2 - line.X1;
        float dy = line.Y2 - line.Y1;
        float length = (dx * dx) + (dy * dy);
        float t = length <= 0f ? 0f : Math.Clamp((((x - line.X1) * dx) + ((y - line.Y1) * dy)) / length, 0f, 1f);
        float px = line.X1 + (t * dx);
        float py = line.Y1 + (t * dy);
        float ex = x - px;
        float ey = y - py;
        return MathF.Sqrt((ex * ex) + (ey * ey));
    }
}
