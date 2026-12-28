using System.Globalization;
using System.Text;

namespace ElliottWave;

/// <summary>One stored pivot. Hold identity uses time, kind, and price. Bar index is not part of the hold.</summary>
public sealed record HeldPivot(DateTime TimeUtc, SwingKind Kind, double Price);

/// <summary>One wave of a held count, including its child waves.</summary>
public sealed record HeldWave(
    PatternFamily Family,
    string Degree,
    WaveDirection Direction,
    PatternPhase Phase,
    IReadOnlyList<HeldPivot> Pivots,
    IReadOnlyList<HeldWave> Children);

/// <summary>
/// A standing count. Degree is the degree at hold time. A later measured degree does not rewrite it.
/// </summary>
public sealed record HeldCount(
    int Version,
    string Id,
    string Symbol,
    string Period,
    PatternFamily Family,
    string Degree,
    WaveDirection Direction,
    PatternPhase Phase,
    DateTime HoldTimeUtc,
    HeldWave Tree,
    IReadOnlyList<DateTime>? CorrectedUtc = null,
    DateTime? VisitTimeUtc = null,
    double? VisitAtr = null,
    int? SwingAtrLength = null,
    double? SwingAtrMultiple = null,
    int? SwingDepth = null)
{
    public const int CurrentVersion = 1;

    public bool HasSwingSettings =>
        SwingAtrLength is int length && length > 0
        && SwingAtrMultiple is double multiple && double.IsFinite(multiple) && multiple > 0
        && SwingDepth is int depth && depth > 0;

    public HeldCount WithSwing(AnalysisRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this with
        {
            SwingAtrLength = request.AtrLength,
            SwingAtrMultiple = request.AtrMultiple,
            SwingDepth = request.Depth,
        };
    }

    public AnalysisRequest HoldRequest(AnalysisRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!HasSwingSettings)
            return request;
        return request with
        {
            AtrLength = SwingAtrLength!.Value,
            AtrMultiple = SwingAtrMultiple!.Value,
            Depth = SwingDepth!.Value,
        };
    }

    public static HeldCount FromPattern(Pattern pattern, string symbol, string period, DateTime holdTimeUtc, double? visitAtr = null, AnalysisRequest? request = null)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        HeldWave tree = WaveFrom(pattern);
        HeldCount held = new(
            CurrentVersion,
            Identity(pattern.Family, tree),
            symbol,
            period,
            pattern.Family,
            pattern.Degree,
            pattern.Direction,
            pattern.Phase,
            DateTime.SpecifyKind(holdTimeUtc, DateTimeKind.Utc),
            tree,
            VisitTimeUtc: DateTime.SpecifyKind(holdTimeUtc, DateTimeKind.Utc),
            VisitAtr: visitAtr);
        return request is null ? held : held.WithSwing(request);
    }

    public string ToText()
    {
        var text = new StringBuilder();
        text.Append("held ").Append(Version.ToString(CultureInfo.InvariantCulture)).Append('\n');
        text.Append("id ").Append(Id).Append('\n');
        text.Append("symbol ").Append(Symbol).Append('\n');
        text.Append("period ").Append(Period).Append('\n');
        text.Append("family ").Append(Family).Append('\n');
        text.Append("degree ").Append(Degree).Append('\n');
        text.Append("direction ").Append(Direction).Append('\n');
        text.Append("phase ").Append(Phase).Append('\n');
        text.Append("hold ").Append(HoldTimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)).Append('\n');
        WriteWave(text, Tree, 0);
        if (CorrectedUtc is not null)
        {
            foreach (DateTime time in CorrectedUtc)
                text.Append("corrected ").Append(time.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)).Append('\n');
        }

        if (VisitTimeUtc is DateTime visit && visit.ToUniversalTime() != HoldTimeUtc.ToUniversalTime())
            text.Append("visit ").Append(visit.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)).Append('\n');

        if (VisitAtr is double visitAtr && double.IsFinite(visitAtr))
            text.Append("atr ").Append(visitAtr.ToString("G17", CultureInfo.InvariantCulture)).Append('\n');

        if (HasSwingSettings)
        {
            text.Append("swing ")
                .Append(SwingAtrLength!.Value.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(SwingAtrMultiple!.Value.ToString("G17", CultureInfo.InvariantCulture)).Append(' ')
                .Append(SwingDepth!.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        return text.ToString();
    }

    public static bool TryParse(string? text, out HeldCount? held)
    {
        held = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string[] lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        int index = 0;
        if (!ReadHeader(lines, ref index, "held", out string versionText)
            || !int.TryParse(versionText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int version)
            || version != CurrentVersion)
            return false;
        if (!ReadHeader(lines, ref index, "id", out string id)
            || !ReadHeader(lines, ref index, "symbol", out string symbol)
            || !ReadHeader(lines, ref index, "period", out string period)
            || !ReadHeader(lines, ref index, "family", out string familyText)
            || !Enum.TryParse(familyText, out PatternFamily family)
            || !ReadHeader(lines, ref index, "degree", out string degree)
            || !ReadHeader(lines, ref index, "direction", out string directionText)
            || !Enum.TryParse(directionText, out WaveDirection direction)
            || !ReadHeader(lines, ref index, "phase", out string phaseText)
            || !Enum.TryParse(phaseText, out PatternPhase phase)
            || !ReadHeader(lines, ref index, "hold", out string holdText)
            || !DateTime.TryParse(holdText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime holdTime))
            return false;
        if (!TryReadWave(lines, ref index, 0, out HeldWave? tree) || tree is null)
            return false;
        var corrected = new List<DateTime>();
        while (index < lines.Length && lines[index].StartsWith("corrected ", StringComparison.Ordinal))
        {
            if (!DateTime.TryParse(lines[index]["corrected ".Length..], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime correctedTime))
                return false;
            corrected.Add(correctedTime.ToUniversalTime());
            index++;
        }

        DateTime? visitTime = null;
        if (index < lines.Length && lines[index].StartsWith("visit ", StringComparison.Ordinal))
        {
            if (!DateTime.TryParse(lines[index]["visit ".Length..], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsedVisit))
                return false;
            visitTime = parsedVisit.ToUniversalTime();
            index++;
        }

        double? visitAtr = null;
        if (index < lines.Length && lines[index].StartsWith("atr ", StringComparison.Ordinal))
        {
            if (!double.TryParse(lines[index]["atr ".Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedAtr))
                return false;
            visitAtr = parsedAtr;
            index++;
        }

        int? swingAtrLength = null;
        double? swingAtrMultiple = null;
        int? swingDepth = null;
        if (index < lines.Length && lines[index].StartsWith("swing ", StringComparison.Ordinal))
        {
            string[] swing = lines[index]["swing ".Length..].Split(' ');
            if (swing.Length != 3
                || !int.TryParse(swing[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedLength)
                || !double.TryParse(swing[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedMultiple)
                || !int.TryParse(swing[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedDepth)
                || parsedLength <= 0
                || !double.IsFinite(parsedMultiple)
                || parsedMultiple <= 0
                || parsedDepth <= 0)
                return false;
            swingAtrLength = parsedLength;
            swingAtrMultiple = parsedMultiple;
            swingDepth = parsedDepth;
            index++;
        }

        while (index < lines.Length && lines[index].Length == 0)
            index++;
        if (index != lines.Length)
            return false;

        held = new HeldCount(version, id, symbol, period, family, degree, direction, phase, holdTime.ToUniversalTime(), tree, corrected, visitTime, visitAtr, swingAtrLength, swingAtrMultiple, swingDepth);
        return true;
    }

    public static string Identity(PatternFamily family, HeldWave tree)
    {
        var text = new StringBuilder();
        text.Append(family);
        AppendIdentity(text, tree);
        return text.ToString();
    }

    public static HeldWave TreeFrom(Pattern pattern) => WaveFrom(pattern);

    private static HeldWave WaveFrom(Pattern pattern) =>
        new(
            pattern.Family,
            pattern.Degree,
            pattern.Direction,
            pattern.Phase,
            pattern.Pivots.Select(pivot => new HeldPivot(pivot.TimeUtc.ToUniversalTime(), pivot.Kind, pivot.Price)).ToArray(),
            pattern.Children.Select(WaveFrom).ToArray());

    private static void AppendIdentity(StringBuilder text, HeldWave wave)
    {
        text.Append('|').Append(wave.Family);
        foreach (HeldPivot pivot in wave.Pivots)
        {
            text.Append('|')
                .Append(pivot.TimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture))
                .Append('|').Append(pivot.Kind)
                .Append('|').Append(pivot.Price.ToString("G17", CultureInfo.InvariantCulture));
        }

        foreach (HeldWave child in wave.Children)
            AppendIdentity(text, child);
    }

    private static void WriteWave(StringBuilder text, HeldWave wave, int depth)
    {
        text.Append("wave\t").Append(depth.ToString(CultureInfo.InvariantCulture)).Append('\t')
            .Append(wave.Family).Append('\t').Append(wave.Degree).Append('\t')
            .Append(wave.Direction).Append('\t').Append(wave.Phase).Append('\n');
        foreach (HeldPivot pivot in wave.Pivots)
        {
            text.Append("pivot ").Append(depth.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(pivot.TimeUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)).Append(' ')
                .Append(pivot.Kind).Append(' ')
                .Append(pivot.Price.ToString("G17", CultureInfo.InvariantCulture)).Append('\n');
        }

        foreach (HeldWave child in wave.Children)
            WriteWave(text, child, depth + 1);
        text.Append("end ").Append(depth.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    private static bool ReadHeader(string[] lines, ref int index, string name, out string value)
    {
        value = "";
        if (index >= lines.Length)
            return false;
        string line = lines[index];
        string prefix = name + " ";
        if (!line.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        value = line[prefix.Length..];
        index++;
        return value.Length > 0 || name is "symbol" or "period";
    }

    private static bool TryReadWave(string[] lines, ref int index, int depth, out HeldWave? wave)
    {
        wave = null;
        if (index >= lines.Length)
            return false;
        string[] parts = lines[index].Split('\t');
        if (parts.Length != 6 || parts[0] != "wave" || parts[1] != depth.ToString(CultureInfo.InvariantCulture))
            return false;
        if (!Enum.TryParse(parts[2], out PatternFamily family)
            || parts[3].Length == 0
            || !Enum.TryParse(parts[4], out WaveDirection direction)
            || !Enum.TryParse(parts[5], out PatternPhase phase))
            return false;
        index++;

        var pivots = new List<HeldPivot>();
        var children = new List<HeldWave>();
        while (index < lines.Length)
        {
            string line = lines[index];
            if (line.StartsWith("pivot ", StringComparison.Ordinal))
            {
                string[] pivot = line.Split(' ');
                if (pivot.Length != 5 || pivot[1] != depth.ToString(CultureInfo.InvariantCulture))
                    return false;
                if (!DateTime.TryParse(pivot[2], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time)
                    || !Enum.TryParse(pivot[3], out SwingKind kind)
                    || !double.TryParse(pivot[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double price))
                    return false;
                pivots.Add(new HeldPivot(time.ToUniversalTime(), kind, price));
                index++;
                continue;
            }

            if (line.StartsWith("wave\t", StringComparison.Ordinal))
            {
                if (!TryReadWave(lines, ref index, depth + 1, out HeldWave? child) || child is null)
                    return false;
                children.Add(child);
                continue;
            }

            if (line == "end " + depth.ToString(CultureInfo.InvariantCulture))
            {
                index++;
                wave = new HeldWave(family, parts[3], direction, phase, pivots, children);
                return pivots.Count > 0;
            }

            return false;
        }

        return false;
    }
}
