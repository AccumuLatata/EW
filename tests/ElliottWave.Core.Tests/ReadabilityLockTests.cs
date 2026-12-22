using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// Locks the current label, evidence, chrome, and panel paint.
/// A later readability pull request may change only the assertion named in the plan.
/// </summary>
public class ReadabilityLockTests
{
    // R-02 changed this assertion to Label plate and Label text. The plate stays.
    [Fact]
    public void Label_plate_is_white_and_label_text_uses_the_degree_color()
    {
        string paint = LabelPaint();
        Assert.Contains("new SolidBrush(LabelPlate)", paint, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate, box.X, box.Y, box.Width, box.Height)", paint, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", paint, StringComparison.Ordinal);
        Assert.Contains("graphics.DrawString(label.Text, labelFont, brush, text.X, text.Y)", paint, StringComparison.Ordinal);
        Assert.DoesNotContain("new SolidBrush(Color.FromArgb(style.Alpha, style.Red, style.Green, style.Blue))", paint, StringComparison.Ordinal);
    }

    // R-02 changed this assertion so the context label uses Label text at full opacity.
    [Fact]
    public void Context_label_uses_degree_alpha()
    {
        string paint = LabelPaint();
        Assert.Contains("DegreeStyle.For(label.Degree, painted, FontSize, label.Context)", paint, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", paint, StringComparison.Ordinal);
        Assert.DoesNotContain("new SolidBrush(Color.FromArgb(style.Alpha, style.Red, style.Green, style.Blue))", paint, StringComparison.Ordinal);
    }

    [Fact]
    public void Label_text_defaults_to_light_on_a_charcoal_plate()
    {
        string indicator = Indicator();
        Assert.Contains("public Color LabelPlate { get; set; } = Color.FromArgb(230, 28, 28, 30);", indicator, StringComparison.Ordinal);
        Assert.Contains("public Color LabelText { get; set; } = Color.FromArgb(245, 245, 245);", indicator, StringComparison.Ordinal);
        string paint = LabelPaint();
        Assert.Contains("new SolidBrush(LabelPlate)", paint, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", paint, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate, box.X, box.Y, box.Width, box.Height)", paint, StringComparison.Ordinal);
        Assert.Contains("graphics.DrawString(label.Text, labelFont, brush, text.X, text.Y)", paint, StringComparison.Ordinal);
    }

    [Fact]
    public void Context_label_uses_the_label_text_color()
    {
        string paint = LabelPaint();
        Assert.Contains("new SolidBrush(LabelText)", paint, StringComparison.Ordinal);
        Assert.DoesNotContain("new SolidBrush(Color.FromArgb(style.Alpha, style.Red, style.Green, style.Blue))", paint, StringComparison.Ordinal);
        int glyph = paint.IndexOf("using Brush brush = new SolidBrush(LabelText);", StringComparison.Ordinal);
        Assert.True(glyph >= 0);
        Assert.DoesNotContain("style.Alpha", paint[glyph..], StringComparison.Ordinal);
    }

    // R-03 changed this assertion so those texts use the label plate and Label text.
    [Fact]
    public void Evidence_text_has_no_plate()
    {
        string indicator = Indicator();
        string evidence = Slice(indicator, "private void DrawEvidenceLabels(", "private static int IndexOf(");
        Assert.Contains("DrawPlatedText(graphics, fibs[i].Label, labelFont, boxes[i].X, boxes[i].Y)", evidence, StringComparison.Ordinal);
        Assert.Contains("DrawPlatedText(graphics, text, labelFont, x, y)", evidence, StringComparison.Ordinal);

        string target = Slice(indicator, "private void DrawTarget(", "private void DrawPlatedText(");
        Assert.Contains("graphics.FillRectangle(targetBrush, left, top, right - left, height)", target, StringComparison.Ordinal);
        Assert.Contains("DrawPlatedText(graphics, text, font, left + 4, top - drawnFontSize - 2)", target, StringComparison.Ordinal);

        string plated = Slice(indicator, "private void DrawPlatedText(", "private void DrawEvidenceLabels(");
        Assert.Contains("new SolidBrush(LabelPlate)", plated, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", plated, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate, x - 2, y - 2, size.Width + 4, size.Height + 4)", plated, StringComparison.Ordinal);
        Assert.Contains("graphics.DrawString(text, textFont, brush, x, y)", plated, StringComparison.Ordinal);
    }

    [Fact]
    public void Evidence_text_uses_the_label_plate()
    {
        string indicator = Indicator();
        string evidence = Slice(indicator, "private void DrawEvidenceLabels(", "private static int IndexOf(");
        Assert.Contains("DrawPlatedText(graphics, fibs[i].Label, labelFont, boxes[i].X, boxes[i].Y)", evidence, StringComparison.Ordinal);
        Assert.Contains("DrawPlatedText(graphics, text, labelFont, x, y)", evidence, StringComparison.Ordinal);

        string target = Slice(indicator, "private void DrawTarget(", "private void DrawPlatedText(");
        Assert.Contains("DrawPlatedText(graphics, text, font, left + 4, top - drawnFontSize - 2)", target, StringComparison.Ordinal);

        string hover = Slice(indicator, "private void DrawHover(", "private string HoverExplanationText(");
        Assert.Contains("DrawPlatedText(graphics, line.Label, labelFont, x, y)", hover, StringComparison.Ordinal);

        string plated = Slice(indicator, "private void DrawPlatedText(", "private void DrawEvidenceLabels(");
        Assert.Contains("new SolidBrush(LabelPlate)", plated, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", plated, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate", plated, StringComparison.Ordinal);
        Assert.DoesNotContain("Goldenrod", plated, StringComparison.Ordinal);
        Assert.DoesNotContain("style.Alpha", plated, StringComparison.Ordinal);
    }

    // R-04 changed this assertion so those plates use Label plate and Label text.
    [Fact]
    public void Chart_chrome_uses_a_gold_plate()
    {
        string indicator = Indicator();
        Assert.DoesNotContain("Brushes.Gold", indicator, StringComparison.Ordinal);
        Assert.DoesNotContain("Brushes.Black", indicator, StringComparison.Ordinal);
        AssertChromeUsesLabelColors(indicator);
    }

    [Fact]
    public void Chart_chrome_uses_the_label_plate()
    {
        AssertChromeUsesLabelColors(Indicator());
    }

    private static void AssertChromeUsesLabelColors(string indicator)
    {
        string status = Slice(indicator, "private void DrawStatus(", "private float DrawPlate(");
        Assert.Contains("new SolidBrush(LabelPlate)", status, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", status, StringComparison.Ordinal);
        Assert.Contains("args.Graphics.FillRectangle(plate, x - 4, y - 2, size.Width + 8, size.Height + 4)", status, StringComparison.Ordinal);
        Assert.Contains("args.Graphics.DrawString(text, statusFont, brush, x, y)", status, StringComparison.Ordinal);

        string plate = Slice(indicator, "private float DrawPlate(", "private float DrawLegend(");
        Assert.Contains("new SolidBrush(LabelPlate)", plate, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", plate, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate, x - 4, y - 2, width + 8, height + 4)", plate, StringComparison.Ordinal);
        Assert.Contains("graphics.DrawString(line, font, brush, area.Right - size.Width - 12, y)", plate, StringComparison.Ordinal);

        string legend = Slice(indicator, "private float DrawLegend(", "private static Graphics? GraphicsFromHdc(");
        Assert.Contains("new SolidBrush(LabelPlate)", legend, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", legend, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate, x - 4, y - 2, width + 8, height + 4)", legend, StringComparison.Ordinal);
        Assert.Contains("graphics.DrawString(text, font, brush, x + 14, y)", legend, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(color)", legend, StringComparison.Ordinal);

        string hover = Slice(indicator, "private void DrawHoverPlate(", "private void OnChartMouseDown(");
        Assert.Contains("new SolidBrush(LabelPlate)", hover, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(LabelText)", hover, StringComparison.Ordinal);
        Assert.Contains("graphics.FillRectangle(plate, x - 4, y - 2, width + 8, height + 4)", hover, StringComparison.Ordinal);
        Assert.Contains("graphics.DrawString(row, font, brush, x, y)", hover, StringComparison.Ordinal);
    }

    // R-05 changed this assertion to the three panel settings and the new defaults.
    [Fact]
    public void Panel_paint_is_white_black_and_nine_pixels()
    {
        AssertPanelUsesSettings();
    }

    [Fact]
    public void Panel_settings_default_to_twelve_charcoal_and_light_text()
    {
        string panel = File.ReadAllText(RepoFile("src", "ElliottWave.Quantower.Panel", "ElliottWavePanel.cs"));
        Assert.Contains("private int fontSize = 12;", panel, StringComparison.Ordinal);
        Assert.Contains("private Color background = Color.FromArgb(28, 28, 30);", panel, StringComparison.Ordinal);
        Assert.Contains("private Color text = Color.FromArgb(245, 245, 245);", panel, StringComparison.Ordinal);
        Assert.Contains("new SettingItemInteger(\"Font size\", fontSize)", panel, StringComparison.Ordinal);
        Assert.Contains("new SettingItemColor(\"Background\", background)", panel, StringComparison.Ordinal);
        Assert.Contains("new SettingItemColor(\"Text\", text)", panel, StringComparison.Ordinal);
        Assert.Contains("renderer?.SetAppearance(fontSize, background, text);", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("ElliottWaveAnalyzer", panel, StringComparison.Ordinal);
        Assert.Contains("renderer?.RedrawBufferedGraphic();", panel, StringComparison.Ordinal);
        AssertPanelUsesSettings();
    }

    private static void AssertPanelUsesSettings()
    {
        string renderer = File.ReadAllText(RepoFile("src", "ElliottWave.Quantower.Panel", "ElliottWaveRenderer.cs"));
        Assert.Contains("new(\"Segoe UI\", 12f, FontStyle.Regular, GraphicsUnit.Pixel)", renderer, StringComparison.Ordinal);
        Assert.Contains("new Font(\"Segoe UI\", next, FontStyle.Regular, GraphicsUnit.Pixel)", renderer, StringComparison.Ordinal);
        Assert.Contains("graphics.Clear(background)", renderer, StringComparison.Ordinal);
        Assert.Contains("new SolidBrush(text)", renderer, StringComparison.Ordinal);
        Assert.Contains("Math.Max(18, (int)Math.Ceiling(size.Height) + 2)", renderer, StringComparison.Ordinal);
        Assert.DoesNotContain("graphics.Clear(Color.White)", renderer, StringComparison.Ordinal);
        Assert.DoesNotContain("new SolidBrush(Color.Black)", renderer, StringComparison.Ordinal);
    }

    [Fact]
    public void Degree_colors_stay_locked()
    {
        string[] painted = ["Minute", "Minuette", "Subminuette"];
        DegreePaint minute = DegreeStyle.For("Minute", painted, 14, context: false);
        DegreePaint minuette = DegreeStyle.For("Minuette", painted, 14, context: false);
        DegreePaint subminuette = DegreeStyle.For("Subminuette", painted, 14, context: false);
        Assert.Equal((40, 90, 200), (minute.Red, minute.Green, minute.Blue));
        Assert.Equal((30, 144, 180), (minuette.Red, minuette.Green, minuette.Blue));
        Assert.Equal((70, 130, 140), (subminuette.Red, subminuette.Green, subminuette.Blue));
    }

    [Fact]
    public void Nested_impulse_scene_stays_locked()
    {
        CountSet counts = ElliottWaveAnalyzer.Analyze(Points(NestedImpulse), Depth3());
        Assert.NotNull(counts.Primary);
        ChartScene scene = SceneBuilder.Build(counts.Primary, Intraday(), context: counts.Context, counts: counts);
        Assert.Equal(26, scene.Lines.Count(line => line.Kind == StrokeKind.Impulse));
        Assert.Equal(34, scene.Lines.Count(line => line.Kind == StrokeKind.Channel));
        Assert.Equal(26, scene.Labels.Count);
        Assert.Contains(scene.Lines, line => line.Kind == StrokeKind.Invalidation);
    }

    private static string LabelPaint()
    {
        string indicator = Indicator();
        return Slice(indicator, "using Brush plate = new SolidBrush(LabelPlate);", "DrawHover(graphics, converter, window, hoverLabels, hoverLines);");
    }

    private static string Indicator() =>
        File.ReadAllText(RepoFile("src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs"));

    private static string Slice(string text, string start, string end)
    {
        int from = text.IndexOf(start, StringComparison.Ordinal);
        int to = text.IndexOf(end, from + start.Length, StringComparison.Ordinal);
        Assert.True(from >= 0 && to > from, start);
        return text[from..to];
    }

    private static string RepoFile(params string[] parts) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", Path.Combine(parts)));

    private static readonly double[] NestedImpulse =
    [
        100, 130, 110, 170, 140, 190,
        170, 180, 150,
        180, 160, 250, 200, 300,
        270, 285, 240,
        280, 250, 360, 310, 400,
    ];

    private static AnalysisRequest Depth3() => new(3, 0.05, 400, 5, 3, Degree.Minute);

    private static SceneOptions Intraday() =>
        new(false, true, false, ShowInvalidation: true, ShowTargets: false, VisibleDegrees: new HashSet<string> { "Subminuette", "Minuette", "Minute" }, ShowContext: true);

    private static Bar[] Points(double[] prices)
    {
        var bars = new Bar[prices.Length];
        DateTime time = new(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < prices.Length; i++)
        {
            bars[i] = new Bar(i, time, prices[i], prices[i], prices[i], prices[i], 1);
            time = time.AddMinutes(1);
        }

        return bars;
    }
}
