using System.Text;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Sources;

public sealed class FileSourceReaderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("flowbizspec-").FullName;

    private readonly FileSourceReader _reader = new();

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithTwoFlowbizBlocks_ReturnsBothWithTheirFirstLine()
    {
        const string markdown = "# Title\n\n```flowbiz\nFLOW a\n  FINISH\n```\n\nText.\n\n```flowbiz\nFLOW b\n```\n";

        FileSourceReader.ExtractFlowbizBlocks(markdown)
            .ShouldBe([new SourceBlockModel("FLOW a\n  FINISH", 4), new SourceBlockModel("FLOW b", 11)]);
    }

    [Fact]
    public void ExtractFlowbizBlocks_IgnoresBlocksInOtherLanguages()
    {
        const string markdown = "```json\n{}\n```\n```\nplain\n```\n```flowbizz\nx\n```\n```flowbiz\nFINISH\n```";

        FileSourceReader.ExtractFlowbizBlocks(markdown).ShouldBe([new SourceBlockModel("FINISH", 11)]);
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithoutAnyFlowbizBlock_ReturnsNothing()
    {
        FileSourceReader.ExtractFlowbizBlocks("# Title\n\nText with ```flowbiz inside.").ShouldBeEmpty();
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithABlockShownInsideAnotherBlock_IgnoresTheInnerOne()
    {
        FileSourceReader.ExtractFlowbizBlocks("````markdown\n```flowbiz\nFINISH\n```\n````").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("~~~ flowbiz\nFINISH\n~~~~")]
    [InlineData("```FlowBiz title=\"a\"\nFINISH\n```   ")]
    [InlineData("```flowbiz\r\nFINISH\r\n```\r\n")]
    [InlineData("```flowbiz\nFINISH")]
    public void ExtractFlowbizBlocks_WithAnyValidFence_ReturnsTheBlock(string markdown)
    {
        FileSourceReader.ExtractFlowbizBlocks(markdown).ShouldBe([new SourceBlockModel("FINISH", 2)]);
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithAnIndentedBlock_RemovesTheIndentationOfTheFence()
    {
        SourceBlockModel block = Extract("- item\n\n  ```flowbiz\n  IF a\n    FINISH\n\n  ```");

        (block.Text, block.FirstLine).ShouldBe(("IF a\n  FINISH\n", 4));
        block.ColumnOffsets.ShouldBe([2, 2, 0]);
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithALineIndentedLessThanItsFence_CountsOnlyTheRemovedColumns()
    {
        SourceBlockModel block = Extract("  ```flowbiz\nIF a\n   FINISH\n  ```");

        block.Text.ShouldBe("IF a\n FINISH");
        block.ColumnOffsets.ShouldBe([0, 2]);
    }

    [Theory]
    [InlineData("- ```flowbiz\n  IF a\n    FINISH\n  ```", 2, 2)]
    [InlineData("1. ```flowbiz\n   IF a\n     FINISH\n   ```", 2, 3)]
    [InlineData("> ```flowbiz\n> IF a\n>   FINISH\n> ```", 2, 2)]
    [InlineData("> [!note]\n> - x\n>   ```flowbiz\n>   IF a\n>     FINISH\n>   ```", 4, 4)]
    [InlineData("- x\n\n\t```flowbiz\n\tIF a\n\t  FINISH\n\t```", 4, 1)]
    public void ExtractFlowbizBlocks_InsideAListOrAQuote_ReturnsTheBlock(string markdown, int firstLine, int offset)
    {
        SourceBlockModel block = Extract(markdown);

        (block.Text, block.FirstLine).ShouldBe(("IF a\n  FINISH", firstLine));
        block.ColumnOffsets.ShouldBe([offset, offset]);
    }

    [Theory]
    [InlineData("- ```bash\n  x\n  ```\n\n```flowbiz\nFINISH\n```", 6)]
    [InlineData("---\ntitle: a\n---\n\n```flowbiz\nFINISH\n```", 6)]
    [InlineData("```flowbiz` is inline code\n\n```flowbiz\nFINISH\n```", 4)]
    public void ExtractFlowbizBlocks_AfterOtherContent_ReturnsTheBlock(string markdown, int firstLine)
    {
        FileSourceReader.ExtractFlowbizBlocks(markdown).ShouldBe([new SourceBlockModel("FINISH", firstLine)]);
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithATabInsideTheBlock_KeepsIt()
    {
        Extract("```flowbiz\nIF a\n\tFINISH\n```").Text.ShouldBe("IF a\n\tFINISH");
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithATabPartlyInTheFenceIndentation_KeepsColumnsInsideTheLine()
    {
        SourceBlockModel block = Extract(" ```flowbiz\n IF a\n\tFINISH\n ```");

        block.Text.ShouldBe("IF a\n   FINISH");
        block.ColumnOffsets.ShouldBe([1, 0]);
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithAnEmptyBlock_ReturnsItWithoutText()
    {
        Extract("```flowbiz\n```").Text.ShouldBeEmpty();
    }

    [Fact]
    public void ExtractFlowbizBlocks_WithAnotherFenceInside_EndsOnlyAtTheMatchingOne()
    {
        FileSourceReader.ExtractFlowbizBlocks("````flowbiz\n```\n~~~~\n```` x\n````")
            .ShouldBe([new SourceBlockModel("```\n~~~~\n```` x", 2)]);
    }

    [Fact]
    public async Task FileSourceReader_WithAFlowbizFile_ReturnsTheWholeTextAsOneBlock()
    {
        string path = await WriteAsync("order.FLOWBIZ", "FLOW a\n  FINISH\n"u8.ToArray());

        (await _reader.ReadAsync(path)).ShouldBe([new SourceBlockModel("FLOW a\n  FINISH\n", 1)]);
    }

    [Fact]
    public async Task FileSourceReader_WithAMarkdownFile_ReturnsItsBlocks()
    {
        string path = await WriteAsync("order.md", "```flowbiz\nFINISH\n```"u8.ToArray());

        (await _reader.ReadAsync(path)).ShouldBe([new SourceBlockModel("FINISH", 2)]);
    }

    [Fact]
    public async Task FileSourceReader_WithANonUtf8File_ThrowsSourceReadException()
    {
        string path = await WriteAsync("order.flowbiz", [0x46, 0xE8, 0x20]);

        await ShouldFailAsync(path, "File is not valid UTF-8");
    }

    [Fact]
    public async Task FileSourceReader_WithAUtf8Bom_ReadsTheTextWithoutIt()
    {
        string path = await WriteAsync("order.flowbiz", [.. Encoding.UTF8.Preamble, .. "FINISH"u8]);

        (await _reader.ReadAsync(path)).ShouldBe([new SourceBlockModel("FINISH", 1)]);
    }

    [Theory]
    [InlineData("missing.flowbiz")]
    [InlineData("missing/order.flowbiz")]
    public async Task FileSourceReader_WithAMissingFile_ThrowsSourceReadException(string name)
    {
        await ShouldFailAsync(Path.Combine(_directory, name), "File not found");
    }

    [Theory]
    [InlineData("order.txt")]
    [InlineData("order")]
    public async Task FileSourceReader_WithAnUnknownExtension_ThrowsSourceReadException(string name)
    {
        string path = await WriteAsync(name, "FINISH"u8.ToArray());

        await ShouldFailAsync(path, "Unknown file type, expected .flowbiz or .md");
    }

    [Fact]
    public async Task FileSourceReader_WithADirectory_ThrowsSourceReadException()
    {
        string path = Path.Combine(_directory, "folder.md");
        Directory.CreateDirectory(path);

        await ShouldFailAsync(path, "File cannot be read");
    }

    private static SourceBlockModel Extract(string markdown)
    {
        return FileSourceReader.ExtractFlowbizBlocks(markdown).ShouldHaveSingleItem();
    }

    private async Task ShouldFailAsync(string path, string reason)
    {
        SourceReadException exception =
            await Should.ThrowAsync<SourceReadException>(() => _reader.ReadAsync(path));
        exception.Message.ShouldBe($"{reason}: {path}");
        exception.Path.ShouldBe(path);
    }

    private async Task<string> WriteAsync(string name, byte[] content)
    {
        string path = Path.Combine(_directory, name);
        await File.WriteAllBytesAsync(path, content);
        return path;
    }
}
