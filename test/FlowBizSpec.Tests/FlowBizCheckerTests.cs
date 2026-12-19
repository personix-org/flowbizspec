using FlowBizSpec.Diagnostics;
using FlowBizSpec.Sources;
using Moq;

namespace FlowBizSpec.Tests;

public sealed class FlowBizCheckerTests
{
    private const string ThreeErrors = "FLOW a\n  ELSE\n    Something.\n   Wrong.\n  WHEN b";

    private readonly Mock<ISourceReader> _reader = new(MockBehavior.Strict);

    [Fact]
    public async Task Check_WithTheFullSpecExample_ReturnsNoDiagnostics()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "SPEC.md");
        (await new FileSourceReader().ReadAsync(path)).ShouldHaveSingleItem().Text.ShouldContain("FLOW Order");

        (await new FlowBizChecker().CheckFileAsync(path)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Check_WithAnErrorInTheSecondBlock_ReportsTheLineOfTheMarkdownFile()
    {
        SetupReader(new SourceBlockModel("FINISH", 14), new SourceBlockModel("FLOW a\n  FINISH\n  WHEN b", 52));

        DiagnosticModel diagnostic = (await Checker().CheckFileAsync("order.md")).ShouldHaveSingleItem();

        (diagnostic.Code, diagnostic.Line, diagnostic.Column).ShouldBe((DiagnosticCodes.UnknownKeyword, 54, 3));
    }

    [Fact]
    public async Task Check_WithABlockContinuingInTheNextOne_ChecksEachBlockAlone()
    {
        SetupReader(new SourceBlockModel("IF a\n  FINISH", 2), new SourceBlockModel("ELSE\n  FINISH", 8));

        (await Checker().CheckFileAsync("order.md")).ShouldHaveSingleItem().Line.ShouldBe(8);
    }

    [Fact]
    public async Task Check_WithSeveralErrors_ReportsAllOfThemSortedByLine()
    {
        SetupReader(new SourceBlockModel(ThreeErrors, 1));

        (await Checker().CheckFileAsync("order.flowbiz"))
            .Select(diagnostic => (diagnostic.Line, diagnostic.Code))
            .ShouldBe(
            [
                (2, DiagnosticCodes.MissingCounterpart),
                (4, DiagnosticCodes.InvalidIndentation),
                (5, DiagnosticCodes.UnknownKeyword),
            ]);
    }

    [Fact]
    public void Check_WithTwoErrorsOnOneLine_SortsThemByColumn()
    {
        Checker().CheckText("ELSE a..-b\n  FINISH").Select(diagnostic => diagnostic.Column).ShouldBe([1, 6]);
    }

    [Fact]
    public async Task Check_WithAnUnreadableFile_LetsTheReasonThrough()
    {
        _reader.Setup(reader => reader.ReadAsync("order.md", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SourceReadException("File not found", "order.md"));

        await Should.ThrowAsync<SourceReadException>(() => Checker().CheckFileAsync("order.md"));
    }

    [Fact]
    public void CheckText_WithTheFullSpecExample_ReturnsNoDiagnostics()
    {
        string specification = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SPEC.md"));
        string example = FileSourceReader.ExtractFlowbizBlocks(specification).ShouldHaveSingleItem().Text;

        new FlowBizChecker().CheckText(example).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(SourceKindEnum.Flowbiz)]
    [InlineData(SourceKindEnum.Markdown)]
    public void CheckText_DoesNotReadFromTheSourceReader(SourceKindEnum kind)
    {
        Checker().CheckText("FINISH", kind).ShouldBeEmpty();

        _reader.VerifyNoOtherCalls();
    }

    [Fact]
    public void CheckText_WithMarkdownKind_ChecksOnlyFlowbizBlocks()
    {
        const string markdown = "WHEN outside\n```json\nWHEN json\n```\n```flowbiz\nWHEN inside\n```";

        Checker().CheckText(markdown, SourceKindEnum.Markdown).ShouldHaveSingleItem().Line.ShouldBe(6);
    }

    [Fact]
    public void CheckText_WithALeadingByteOrderMark_IgnoresIt()
    {
        Checker().CheckText("\uFEFFWHEN a").ShouldHaveSingleItem().Column.ShouldBe(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    public void CheckText_WithNothingToCheck_ReturnsNoDiagnostics(string text)
    {
        Checker().CheckText(text).ShouldBeEmpty();
    }

    private FlowBizChecker Checker()
    {
        return new FlowBizChecker(_reader.Object);
    }

    private void SetupReader(params SourceBlockModel[] blocks)
    {
        _reader.Setup(reader => reader.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(blocks);
    }
}
