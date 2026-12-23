namespace ElliottWave;

/// <summary>
/// Show targets modes. A boolean true maps to Selected.
/// </summary>
public enum TargetMode
{
    Off,
    Selected,
    Clusters,
    Both,
}

/// <summary>
/// Reads a saved Show targets value. Older workspaces stored a checkbox.
/// </summary>
public static class TargetModes
{
    public static bool TryRead(object? value, out TargetMode mode)
    {
        switch (value)
        {
            case TargetMode saved:
                mode = saved;
                return true;
            case bool flag:
                mode = flag ? TargetMode.Selected : TargetMode.Off;
                return true;
            case int index when Enum.IsDefined(typeof(TargetMode), index):
                mode = (TargetMode)index;
                return true;
            case string text when Enum.TryParse(text, ignoreCase: true, out TargetMode parsed) && Enum.IsDefined(parsed):
                mode = parsed;
                return true;
            default:
                mode = TargetMode.Off;
                return false;
        }
    }
}
