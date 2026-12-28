using System.Text;

namespace FlowBizSpec.Cli.Tests;

public sealed class CliApplicationTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("flowbiz-").FullName;

    private readonly StringWriter _output = new() { NewLine = "\n" };

    private readonly StringWriter _error = new() { NewLine = "\n" };

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task RunAsync_WithAValidFile_ReturnsSuccessAndPrintsNothing()
    {
        string path = Write("order.flowbiz", "FLOW a\n  FINISH\n");

        (await RunAsync([], "check", path)).ShouldBe(CliApplication.Success);

        _output.ToString().ShouldBeEmpty();
        _error.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_WithErrorsInAFile_PrintsThemWithThePathAsGiven()
    {
        string path = Write("order.flowbiz", "FLOW a\n\tFINISH\n");

        (await RunAsync([], "check", path)).ShouldBe(CliApplication.ErrorsFound);

        _output.ToString().ShouldBe($"{path}:2:1: error FBS0001: Tab used for indentation\n");
        _error.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_WithADash_ChecksStandardInput()
    {
        (await RunAsync("WHEN účetní"u8.ToArray(), "check", "-")).ShouldBe(CliApplication.ErrorsFound);

        _output.ToString().ShouldStartWith("stdin:1:1: error FBS0003");
    }

    [Fact]
    public async Task RunAsync_WithADashAndMarkdownKind_ChecksOnlyFlowbizBlocks()
    {
        byte[] input = "WHEN outside\n```flowbiz\nFINISH\n```"u8.ToArray();

        (await RunAsync(input, "check", "-", "--kind", "markdown")).ShouldBe(CliApplication.Success);
    }

    [Fact]
    public async Task RunAsync_WithStandardInputThatIsNotUtf8_ReturnsCannotRun()
    {
        (await RunAsync([0x46, 0xE8, 0x20], "check", "-")).ShouldBe(CliApplication.CannotRun);

        _error.ToString().ShouldBe("flowbiz: Text is not valid UTF-8: stdin\n");
    }

    [Fact]
    public async Task RunAsync_WithAnUnreadableFile_PrintsTheReason()
    {
        (await RunAsync([], "check", "missing.flowbiz")).ShouldBe(CliApplication.CannotRun);

        _error.ToString().ShouldBe("flowbiz: File not found: missing.flowbiz\n");
        _output.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_GenerateWithAValidFile_PrintsThePathOfTheDefinition()
    {
        string path = Write("order.flowbiz", "FLOW a flow..order\n  One. step..one\n");

        (await RunAsync([], "generate", path)).ShouldBe(CliApplication.Success);

        _output.ToString().ShouldBe($"{Path.Combine(_directory, "order.json")}\n");
        _error.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_GenerateWithErrors_PrintsThemWithThePathAsGiven()
    {
        string path = Write("order.flowbiz", "FLOW a flow..order\n  One.\n");

        (await RunAsync([], "generate", path)).ShouldBe(CliApplication.ErrorsFound);

        _output.ToString().ShouldStartWith($"{path}:2:3: error FBS0031: ");
    }

    [Fact]
    public async Task RunAsync_GenerateIntoAFile_PrintsTheReason()
    {
        string path = Write("order.flowbiz", "FLOW a flow..order\n  One. step..one\n");

        (await RunAsync([], "generate", path, "--output", path)).ShouldBe(CliApplication.CannotRun);

        _error.ToString().ShouldBe($"flowbiz: Definition cannot be written: {Path.Combine(path, "order.json")}\n");
    }

    [Fact]
    public async Task RunAsync_WithAWrongGenerateCommand_PrintsItsUsage()
    {
        (await RunAsync([], "generate")).ShouldBe(CliApplication.CannotRun);

        _error.ToString().ShouldContain("--output");
    }

    [Theory]
    [InlineData]
    [InlineData("check")]
    [InlineData("check", "a.md", "b.md")]
    [InlineData("check", "-", "--kind", "word")]
    [InlineData("check", "a.md", "--kind", "markdown")]
    [InlineData("inspect", "a.md")]
    public async Task RunAsync_WithAWrongCommand_PrintsTheReasonAndUsage(params string[] args)
    {
        (await RunAsync([], args)).ShouldBe(CliApplication.CannotRun);

        _error.ToString().ShouldContain("flowbiz: ");
        _error.ToString().ShouldContain("Usage:");
        _output.ToString().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("check", "--help")]
    [InlineData("generate", "--help")]
    public async Task RunAsync_WithHelp_PrintsUsageAndReturnsSuccess(params string[] args)
    {
        (await RunAsync([], args)).ShouldBe(CliApplication.Success);

        _output.ToString().ShouldContain("Usage:");
        _error.ToString().ShouldBeEmpty();
    }

    private Task<int> RunAsync(byte[] input, params string[] args)
    {
        CliApplication application = new(
            new FlowBizChecker(), new FlowBizGenerator(), new MemoryStream(input), _output, _error);
        return application.RunAsync(args);
    }

    private string Write(string name, string content)
    {
        string path = Path.Combine(_directory, name);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return path;
    }
}
