namespace ElliottWave;

/// <summary>
/// Orthodox degree names, smallest first. The measured degree is the top pattern.
/// Child degrees walk down this list and stop at Submicro.
/// </summary>
public static class Degree
{
    public const int DefaultDepth = 3;
    public const int MaxDepth = 5;
    public const string Minute = "Minute";

    public static readonly string[] SmallestToLargest =
    [
        "Submicro",
        "Micro",
        "Subminuette",
        "Minuette",
        "Minute",
        "Minor",
        "Intermediate",
        "Primary",
        "Cycle",
        "Supercycle",
        "Grand Supercycle",
    ];

    public static string Normalize(string? degree) =>
        degree is not null && Array.IndexOf(SmallestToLargest, degree) >= 0 ? degree : Minute;

    private static string GlyphDegree(string? degree) =>
        degree is not null && Array.IndexOf(SmallestToLargest, degree) >= 0 ? degree : "Intermediate";

    public static string Child(string degree)
    {
        int index = Array.IndexOf(SmallestToLargest, Normalize(degree));
        return index <= 0 ? SmallestToLargest[0] : SmallestToLargest[index - 1];
    }

    public static string Lower(string degree, int steps)
    {
        string current = Normalize(degree);
        for (int i = 0; i < steps; i++)
            current = Child(current);
        return current;
    }

    public static string MotiveGlyph(string? degree, int wave)
    {
        string[] glyphs = GlyphDegree(degree) switch
        {
            "Grand Supercycle" or "Supercycle" or "Cycle" => ["((I))", "((II))", "((III))", "((IV))", "((V))"],
            "Primary" => ["(I)", "(II)", "(III)", "(IV)", "(V)"],
            "Minor" => ["1", "2", "3", "4", "5"],
            "Minute" => ["((i))", "((ii))", "((iii))", "((iv))", "((v))"],
            "Minuette" => ["(i)", "(ii)", "(iii)", "(iv)", "(v)"],
            "Subminuette" => ["i", "ii", "iii", "iv", "v"],
            "Micro" => ["i Micro", "ii Micro", "iii Micro", "iv Micro", "v Micro"],
            "Submicro" => ["i Submicro", "ii Submicro", "iii Submicro", "iv Submicro", "v Submicro"],
            _ => ["(1)", "(2)", "(3)", "(4)", "(5)"],
        };
        int index = Math.Clamp(wave, 1, 5) - 1;
        return glyphs[index];
    }

    public static string CorrectiveGlyph(string? degree, int wave)
    {
        string[] glyphs = GlyphDegree(degree) switch
        {
            "Grand Supercycle" or "Supercycle" or "Cycle" => ["((a))", "((b))", "((c))", "((d))", "((e))"],
            "Primary" => ["(a)", "(b)", "(c)", "(d)", "(e)"],
            "Minor" => ["A", "B", "C", "D", "E"],
            "Minute" => ["((a))", "((b))", "((c))", "((d))", "((e))"],
            "Minuette" => ["(a)", "(b)", "(c)", "(d)", "(e)"],
            "Subminuette" => ["a", "b", "c", "d", "e"],
            "Micro" => ["a Micro", "b Micro", "c Micro", "d Micro", "e Micro"],
            "Submicro" => ["a Submicro", "b Submicro", "c Submicro", "d Submicro", "e Submicro"],
            _ => ["(A)", "(B)", "(C)", "(D)", "(E)"],
        };
        int index = Math.Clamp(wave, 1, 5) - 1;
        return glyphs[index];
    }

    public static string Letter(string? degree, char letter)
    {
        string sample = CorrectiveGlyph(degree, 1);
        char source = sample.Contains('A') ? 'A' : 'a';
        char target = source == 'A' ? char.ToUpperInvariant(letter) : char.ToLowerInvariant(letter);
        return sample.Replace(source, target);
    }
}
