namespace MarkdownLocalize.Tests;

public class CodeMaskTests
{
    [Fact]
    public void Mask_TextWithoutCode_IsReturnedAsItIs()
    {
        string masked = CodeMask.Mask("Hello, world!", out List<string> spans);

        Assert.Equal("Hello, world!", masked);
        Assert.Empty(spans);
    }

    [Fact]
    public void Mask_InlineCode_IsReplacedWithNumberedPlaceholders()
    {
        string masked = CodeMask.Mask("Use `Country Identifier` and `Id` here.", out List<string> spans);

        Assert.Equal("Use {{1}} and {{2}} here.", masked);
        Assert.Equal(["`Country Identifier`", "`Id`"], spans);
    }

    [Fact]
    public void Mask_Placeholder_ReplacesTheCodeIncludingAngleBracketsAndSpaces()
    {
        string masked = CodeMask.Mask("Open `http://<hostname>/<ModuleName>` now", out List<string> spans);

        Assert.Equal("Open {{1}} now", masked);
        Assert.Equal(["`http://<hostname>/<ModuleName>`"], spans);
    }

    [Fact]
    public void Mask_CodeBlock_IsOnePlaceholderWithItsLineBreaks()
    {
        string masked = CodeMask.Mask("Run:\n```\nSave();\nLoad();\n```\nThen stop.", out List<string> spans);

        Assert.Equal("Run:\n{{1}}\nThen stop.", masked);
        Assert.Equal(["```\nSave();\nLoad();\n```"], spans);
    }

    [Fact]
    public void Mask_DoubleBacktickSpanWithABacktickInside_IsOneSpan()
    {
        string masked = CodeMask.Mask("Type ``a`b`` please", out List<string> spans);

        Assert.Equal("Type {{1}} please", masked);
        Assert.Equal(["``a`b``"], spans);
    }

    [Fact]
    public void Mask_TextThatAlreadyHasAPlaceholderLikeText_IsNotMasked()
    {
        string masked = CodeMask.Mask("Use {{1}} and `Id`", out List<string> spans);

        Assert.Equal("Use {{1}} and `Id`", masked);
        Assert.Empty(spans);
    }

    [Theory]
    [InlineData("{{1}}", false)]
    [InlineData("{{1}} {{2}}.", false)]
    [InlineData("{{1}} 2024", true)]
    [InlineData("Use {{1}}", true)]
    [InlineData("{{1}}를 사용", true)]
    public void HasTranslatableText_OnlyLettersOutsideThePlaceholders_Count(string masked, bool expected)
    {
        Assert.Equal(expected, CodeMask.HasTranslatableText(masked));
    }

    [Fact]
    public void TryUnmask_PlaceholdersInAnotherOrder_PutsEachSpanBackWhereItsPlaceholderIs()
    {
        bool ok = CodeMask.TryUnmask("{{2}}를 사용하고 {{1}}도 사용", ["`A`", "`B`"], out string restored);

        Assert.True(ok);
        Assert.Equal("`B`를 사용하고 `A`도 사용", restored);
    }

    [Fact]
    public void TryUnmask_NoSpans_ReturnsTheTextAsItIs()
    {
        bool ok = CodeMask.TryUnmask("Hola", [], out string restored);

        Assert.True(ok);
        Assert.Equal("Hola", restored);
    }

    [Theory]
    [InlineData("Usa solo uno {{1}}")]
    [InlineData("Usa {{1}} y {{1}}")]
    [InlineData("Usa {{1}} y {{3}}")]
    [InlineData("Usa {{1}}, {{2}} y {{3}}")]
    [InlineData("Usa {1} y {{2}}")]
    [InlineData("Usa `A` y `B`")]
    public void TryUnmask_PlaceholderDroppedRepeatedChangedOrInvented_IsRejected(string translated)
    {
        Assert.False(CodeMask.TryUnmask(translated, ["`A`", "`B`"], out _));
    }

    [Fact]
    public void MaskAndUnmask_RoundTrip_GivesTheOriginalText()
    {
        const string TEXT = "Call `GetUser(Id)` or\n```\nSave();\n```\nand `<ul>`.";
        string masked = CodeMask.Mask(TEXT, out List<string> spans);

        Assert.True(CodeMask.TryUnmask(masked, spans, out string restored));
        Assert.Equal(TEXT, restored);
    }
}
