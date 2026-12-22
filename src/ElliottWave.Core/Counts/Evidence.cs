namespace ElliottWave;

public enum StrokeKind
{
    Impulse,
    Fibonacci,
    Channel,
    Invalidation,
    Target,
}

public sealed record RuleCheck(string Rule, bool Passed, bool Required, string Detail);

public sealed record FibEvidence(
    string Name,
    DateTime FromTime,
    DateTime ToTime,
    double FromPrice,
    double LevelPrice,
    double ExpectedRatio,
    double ActualRatio,
    double Deviation)
{
    public bool WithinGuideline => Deviation <= 0.08;
}

public sealed record ChannelLine(
    string Name,
    DateTime Time1,
    double Price1,
    DateTime Time2,
    double Price2,
    int Bar1 = -1,
    int Bar2 = -1);

public sealed record ChannelEvidence(string Name, ChannelLine Base, ChannelLine Parallel, double Deviation);

public sealed record EvidenceSelection(StrokeKind Kind, string Name, double ExpectedRatio);

public sealed record ChartLine(
    StrokeKind Kind,
    DateTime Time1,
    double Price1,
    DateTime Time2,
    double Price2,
    string Label,
    bool Emphasized = false,
    int? Bar1 = null,
    int? Bar2 = null,
    string Degree = "",
    bool Context = false,
    bool Cluster = false);

public sealed record ChartLabel(DateTime Time, double Price, string Text, bool Above, bool Hollow = false, string Degree = "", int Stack = 0, int BarIndex = -1, bool Context = false);

public sealed record ChartScene(
    IReadOnlyList<ChartLine> Lines,
    IReadOnlyList<ChartLabel> Labels,
    string? Reasoning);
