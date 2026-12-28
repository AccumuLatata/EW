using Xunit;

namespace ElliottWave.Tests;

public class PointerPromptTests
{
    [Fact]
    public void Pointer_mode_names_the_waiting_click()
    {
        Assert.Equal("Pin origin: click a bar. Pointer Off cancels.", PointerPrompt.Sentence("Pin origin", 0, false, false));
        Assert.Equal("Force pivot: click a bar. Pointer Off cancels.", PointerPrompt.Sentence("Force pivot", 0, false, false));
        Assert.Equal("Deepen wave: click a wave. Pointer Off cancels.", PointerPrompt.Sentence("Deepen wave", 0, false, false));
        Assert.Equal("Mark analyst pivot: click a bar high or low. Pointer Off cancels.", PointerPrompt.Sentence("Mark analyst pivot", 0, false, false));
        Assert.Equal("Mark analyst pivot: click a bar high or low. Pointer Off cancels. Marks: 2.", PointerPrompt.Sentence("Mark analyst pivot", 2, false, false));
        Assert.Equal("Move held pivot: click the held pivot. Pointer Off cancels.", PointerPrompt.Sentence("Move held pivot", 0, false, false));
        Assert.Equal("Click the new bar. Pointer Off cancels.", PointerPrompt.Sentence("Move held pivot", 0, true, false));
        Assert.DoesNotContain("Selected pivot", PointerPrompt.Sentence("Move held pivot", 0, true, false), StringComparison.Ordinal);
        Assert.Equal("", PointerPrompt.Sentence("Off", 0, false, false));
        Assert.Equal("", PointerPrompt.Sentence("Pin origin", 0, false, true));
    }

    [Fact]
    public void Chart_status_reads_the_mode_sentence_and_redraws_each_handled_click()
    {
        string indicator = Indicator();
        int status = indicator.IndexOf("private string ChartStatus()", StringComparison.Ordinal);
        int statusEnd = indicator.IndexOf("private string WithActionNotice", status, StringComparison.Ordinal);
        Assert.True(status >= 0 && statusEnd > status);
        string statusBlock = indicator[status..statusEnd];
        Assert.Equal(3, Count(statusBlock, "return WithPointerFeedback("));
        Assert.Contains("PointerPrompt.Sentence", indicator, StringComparison.Ordinal);
        Assert.Contains("pointerNotice", statusBlock, StringComparison.Ordinal);

        int mouse = indicator.IndexOf("private void OnChartMouseDown", StringComparison.Ordinal);
        int mouseEnd = indicator.IndexOf("private static Pattern? WaveAt", mouse, StringComparison.Ordinal);
        Assert.True(mouse >= 0 && mouseEnd > mouse);
        string mouseBlock = indicator[mouse..mouseEnd];
        int firstHandled = mouseBlock.IndexOf("Pointer == PointerMode.MovePivot", StringComparison.Ordinal);
        Assert.True(firstHandled > 0);
        string early = mouseBlock[..firstHandled];
        Assert.Equal(3, Count(early, "return;"));
        Assert.DoesNotContain("RedrawBuffer", early, StringComparison.Ordinal);

        int move = mouseBlock.IndexOf("Pointer == PointerMode.MovePivot", StringComparison.Ordinal);
        int deepen = mouseBlock.IndexOf("Pointer == PointerMode.DeepenWave", move, StringComparison.Ordinal);
        string moveBlock = mouseBlock[move..deepen];
        Assert.Contains("RedrawBuffer", moveBlock, StringComparison.Ordinal);
        Assert.Contains("PointerPrompt.NoHeldCount", moveBlock, StringComparison.Ordinal);
        Assert.Equal("No held count.", PointerPrompt.NoHeldCount);

        int mark = mouseBlock.IndexOf("Pointer == PointerMode.MarkAnalystPivot", StringComparison.Ordinal);
        int afterMark = mouseBlock.IndexOf("Pointer = PointerMode.Off", mark, StringComparison.Ordinal);
        string markBlock = mouseBlock[mark..afterMark];
        Assert.Contains("RedrawBuffer", markBlock, StringComparison.Ordinal);
        Assert.Contains("return;", markBlock, StringComparison.Ordinal);

        string finish = mouseBlock[afterMark..];
        Assert.Contains("RedrawBuffer", finish, StringComparison.Ordinal);
        Assert.Contains("PointerPrompt.NoWave", mouseBlock, StringComparison.Ordinal);
        Assert.Equal("No wave at that bar.", PointerPrompt.NoWave);

        Assert.Contains("pointerChangedByClick = true", mouseBlock, StringComparison.Ordinal);

        int apply = indicator.IndexOf("private void ApplyPointer()", StringComparison.Ordinal);
        int applyEnd = indicator.IndexOf("private void ApplyPanelAction()", apply, StringComparison.Ordinal);
        string applyBlock = indicator[apply..applyEnd];
        Assert.Contains("if (Pointer != seenPointer && !pointerChangedByClick)", applyBlock, StringComparison.Ordinal);
        Assert.Contains("pointerChangedByClick = false", applyBlock, StringComparison.Ordinal);
        Assert.Contains("Choose one action.", applyBlock, StringComparison.Ordinal);
        int conflict = applyBlock.IndexOf("armed > 1", StringComparison.Ordinal);
        int conflictNotice = applyBlock.IndexOf("pointerNotice = \"\"", conflict, StringComparison.Ordinal);
        int armedOne = applyBlock.IndexOf("if (armed == 1)", StringComparison.Ordinal);
        Assert.True(conflict >= 0 && conflictNotice > conflict && armedOne > conflictNotice);
        string armedBlock = applyBlock[armedOne..applyBlock.IndexOf("if (Pointer == PointerMode.MovePivot)", armedOne, StringComparison.Ordinal)];
        Assert.DoesNotContain("pointerNotice", armedBlock, StringComparison.Ordinal);

        int analysis = indicator.IndexOf("string analysis = AnalysisSignature.Build(", StringComparison.Ordinal);
        int display = indicator.IndexOf("string display =", StringComparison.Ordinal);
        string signature = indicator[analysis..display];
        Assert.DoesNotContain("Pointer", signature, StringComparison.Ordinal);
    }

    private static int Count(string text, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static string Indicator() =>
        File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ElliottWave.Quantower", "ElliottWaveIndicator.cs")));
}
