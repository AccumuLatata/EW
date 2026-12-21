namespace ElliottWave;

public readonly record struct LabelBox(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;

    public float Bottom => Y + Height;

    public float CenterX => X + (Width / 2f);
}

/// <summary>
/// Places one chart label. Coordinates are pixels. The helper does not measure text.
/// </summary>
public static class LabelLayout
{
    public const int MaxPaintedStack = 3;

    public static (LabelBox Text, LabelBox Plate) Place(
        float pivotX,
        float pivotY,
        bool above,
        float textWidth,
        float textHeight,
        float previousEdge)
    {
        const float pad = 2f;
        float plateWidth = textWidth + (pad * 2f);
        float plateHeight = textHeight + (pad * 2f);
        float plateX = pivotX - (plateWidth / 2f);
        float plateY = above
            ? previousEdge - Gap(pivotY, previousEdge) - plateHeight
            : previousEdge + Gap(pivotY, previousEdge);
        var plate = new LabelBox(plateX, plateY, plateWidth, plateHeight);
        var text = new LabelBox(plateX + pad, plateY + pad, textWidth, textHeight);
        return (text, plate);
    }

    public static float OuterEdge(LabelBox plate, bool above) => above ? plate.Y : plate.Bottom;

    private static float Gap(float pivotY, float previousEdge) =>
        Math.Abs(previousEdge - pivotY) < 0.01f ? 8f : 2f;
}
