namespace ElliottWave;

/// <summary>
/// Chart sentences for a Pointer mode that is waiting for a click.
/// The mode is a name, so the chart host enum stays out of Core.
/// </summary>
public static class PointerPrompt
{
    public const string NoHeldCount = "No held count.";

    public const string NoWave = "No wave at that bar.";

    public static string Sentence(string mode, int analystMarks, bool heldPivotSelected, bool conflict)
    {
        if (conflict || string.IsNullOrEmpty(mode) || mode == "Off")
            return "";

        return mode switch
        {
            "Pin origin" => "Pin origin: click a bar. Pointer Off cancels.",
            "Force pivot" => "Force pivot: click a bar. Pointer Off cancels.",
            "Deepen wave" => "Deepen wave: click a wave. Pointer Off cancels.",
            "Mark analyst pivot" => analystMarks > 0
                ? "Mark analyst pivot: click a bar high or low. Pointer Off cancels. Marks: " + analystMarks + "."
                : "Mark analyst pivot: click a bar high or low. Pointer Off cancels.",
            "Move held pivot" => heldPivotSelected
                ? "Click the new bar. Pointer Off cancels."
                : "Move held pivot: click the held pivot. Pointer Off cancels.",
            _ => "",
        };
    }
}
