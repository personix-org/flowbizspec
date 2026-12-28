using FlowBizSpec.Definitions;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Graph;
using FlowBizSpec.Sources;
using Moq;

namespace FlowBizSpec.Tests;

public sealed class FlowBizGeneratorTests
{
    private const string Folder = "definitions";

    private readonly Mock<ISourceReader> _reader = new(MockBehavior.Strict);

    private readonly Mock<IDefinitionWriter> _writer = new(MockBehavior.Strict);

    private IReadOnlyList<FlowGraphModel> _written = [];

    [Fact]
    public async Task FlowBizGenerator_WithTwoFlows_WritesOneFileForEach()
    {
        SetupReader("FLOW a flow..a\n  One. step..one\nFLOW b flow..b\n  Two. step..two");
        SetupWriter();

        GenerationResultModel result = await Generator().GenerateFileAsync("order.flowbiz", Folder);

        result.Diagnostics.ShouldBeEmpty();
        result.Files.ShouldBe(["a.json", "b.json"]);
        _written.Select(graph => graph.Id).ShouldBe(["a", "b"]);
    }

    [Fact]
    public async Task FlowBizGenerator_WithMarkdown_UsesOnlyFlowbizBlocks()
    {
        string path = Path.Combine(Directory.CreateTempSubdirectory("flowbiz-md-").FullName, "order.md");
        try
        {
            const string block = "```flowbiz\nFLOW a flow..a\n  One. step..one\n```\n";
            await File.WriteAllTextAsync(path, $"WHEN outside\n\n```text\nFLOW no\n```\n\n{block}");

            GenerationResultModel result = await new FlowBizGenerator().GenerateFileAsync(path);

            result.Diagnostics.ShouldBeEmpty();
            result.Files.ShouldBe([Path.Combine(Path.GetDirectoryName(path)!, "a.json")]);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public async Task FlowBizGenerator_WithFlowsInTwoBlocks_WritesBoth()
    {
        SetupReader("FLOW a flow..a\n  One. step..one", "FLOW b flow..b\n  One. step..one");
        SetupWriter();

        (await Generator().GenerateFileAsync("order.md", Folder)).Files.Count.ShouldBe(2);
    }

    [Fact]
    public async Task FlowBizGenerator_WithTheSameFlowIdInTwoBlocks_ReportsIt()
    {
        SetupReader("FLOW a flow..a\n  One. step..one", "FLOW b flow..a\n  One. step..one");

        (await Generator().GenerateFileAsync("order.md", Folder)).Diagnostics
            .ShouldHaveSingleItem().Code.ShouldBe(DiagnosticCodes.DuplicateId);
    }

    [Fact]
    public async Task FlowBizGenerator_WithASyntaxError_DoesNotBuildTheGraph()
    {
        // The step has no id, which only the graph would report.
        SetupReader("FLOW a flow..a\n  One.\n  IF x");

        (await Generator().GenerateFileAsync("order.flowbiz", Folder)).Diagnostics
            .ShouldHaveSingleItem().Code.ShouldBe(DiagnosticCodes.EmptyBlock);
    }

    [Fact]
    public async Task FlowBizGenerator_WithAnErrorInOneOfTwoFlows_WritesNeither()
    {
        SetupReader("FLOW a flow..a\n  One. step..one\nFLOW b flow..b\n  Two.");

        GenerationResultModel result = await Generator().GenerateFileAsync("order.flowbiz", Folder);

        result.Files.ShouldBeEmpty();
        _writer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FlowBizGenerator_WithAnyError_DoesNotCallTheWriter()
    {
        SetupReader("FLOW a flow..a\n  One.");

        (await Generator().GenerateFileAsync("order.flowbiz", Folder)).Diagnostics
            .ShouldHaveSingleItem().Code.ShouldBe(DiagnosticCodes.MissingStepId);
        _writer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FlowBizGenerator_WithSeveralErrors_SortsThemByLine()
    {
        // Lines outside a flow are looked for first, so they are found before the flow without an id.
        SetupReader("FLOW a\n  One. step..one\nStray.");

        IEnumerable<int> lines = (await Generator().GenerateFileAsync("order.flowbiz", Folder)).Diagnostics
            .Select(diagnostic => diagnostic.Line);

        lines.ShouldBe([1, 3]);
    }

    [Fact]
    public async Task FlowBizGenerator_WithTheSameStepIdInTwoFlows_AcceptsIt()
    {
        SetupReader("FLOW a flow..a\n  One. step..one\nFLOW b flow..b\n  One. step..one");
        SetupWriter();

        (await Generator().GenerateFileAsync("order.flowbiz", Folder)).Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task FlowBizGenerator_WithRunFlowNotDescribedHere_AcceptsIt()
    {
        SetupReader("FLOW a flow..a\n  RUN FLOW Elsewhere flow..elsewhere step..one");
        SetupWriter();

        (await Generator().GenerateFileAsync("order.flowbiz", Folder)).Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("order.flowbiz", "")]
    [InlineData("docs/order.flowbiz", "docs")]
    public async Task FlowBizGenerator_WithoutAFolder_WritesNextToTheDescription(string path, string folder)
    {
        SetupReader("FLOW a flow..a\n  One. step..one");
        SetupWriter(folder);

        await Generator().GenerateFileAsync(path);

        _written.Count.ShouldBe(1);
    }

    [Fact]
    public async Task FlowBizGenerator_WithAnUnreadableFile_LetsTheReasonThrough()
    {
        _reader.Setup(reader => reader.ReadAsync("order.md", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SourceReadException("File not found", "order.md"));

        await Should.ThrowAsync<SourceReadException>(() => Generator().GenerateFileAsync("order.md", Folder));
    }

    private FlowBizGenerator Generator()
    {
        return new FlowBizGenerator(_reader.Object, _writer.Object);
    }

    private void SetupReader(params string[] blocks)
    {
        _reader.Setup(reader => reader.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. blocks.Select((text, index) => new SourceBlockModel(text, 1 + (100 * index)))]);
    }

    private void SetupWriter(string folder = Folder)
    {
        _writer.Setup(
                writer => writer.WriteAsync(
                    It.IsAny<IReadOnlyList<FlowGraphModel>>(), folder, It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyList<FlowGraphModel> graphs, string _, CancellationToken _) => _written = graphs)
            .ReturnsAsync(
                (IReadOnlyList<FlowGraphModel> graphs, string _, CancellationToken _) =>
                    [.. graphs.Select(graph => $"{graph.Id}.json")]);
    }
}
