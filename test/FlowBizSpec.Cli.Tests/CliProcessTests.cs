using System.Diagnostics;
using System.Text;

namespace FlowBizSpec.Cli.Tests;

/// <summary>Runs the built command line as a separate process, the way an author or a build does.</summary>
[Trait("Category", "E2E")]
public sealed class CliProcessTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("flowbiz-e2e-").FullName;

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task Cli_CheckWithAValidFile_ExitsWithZeroAndPrintsNothing()
    {
        Write("order.flowbiz", "FLOW Objednávka flow..order\n  Zavolej zákazníkovi. actor..účetní\n  FINISH\n");

        (await RunAsync(null, "check", "order.flowbiz")).ShouldBe((0, string.Empty, string.Empty));
    }

    [Fact]
    public async Task Cli_CheckWithErrors_ExitsWithOne()
    {
        Write("order.flowbiz", "FLOW a\n  Zaplať. actor..-účetní\n");

        (int exitCode, string output, _) = await RunAsync(null, "check", "order.flowbiz");

        exitCode.ShouldBe(1);
        output.TrimEnd().ShouldBe(
            "order.flowbiz:2:11: error FBS0005: Invalid tag 'actor..-účetní': value starts with '-'");
    }

    [Fact]
    public async Task Cli_CheckWithADash_ReadsStandardInput()
    {
        (int exitCode, string output, _) = await RunAsync("FLOW a\n\tFINISH\n", "check", "-");

        exitCode.ShouldBe(1);
        output.TrimEnd().ShouldBe("stdin:2:1: error FBS0001: Tab used for indentation");
    }

    [Fact]
    public async Task Cli_CheckWithAMissingFile_ExitsWithTwoAndPrintsTheReason()
    {
        (int exitCode, string output, string error) = await RunAsync(null, "check", "missing.flowbiz");

        exitCode.ShouldBe(2);
        output.ShouldBeEmpty();
        error.TrimEnd().ShouldBe("flowbiz: File not found: missing.flowbiz");
    }

    [Fact]
    public async Task Cli_CheckWithAnUnknownExtension_ExitsWithTwo()
    {
        Write("order.txt", "FINISH");

        (await RunAsync(null, "check", "order.txt")).ExitCode.ShouldBe(2);
    }

    [Fact]
    public async Task Cli_CheckWithTry_ExitsWithZero()
    {
        Write("order.flowbiz", "FLOW a\n  TRY\n    Zaplať.\n  ON FAILURE\n    FAIL peníze nedorazily\n");

        (await RunAsync(null, "check", "order.flowbiz")).ExitCode.ShouldBe(0);
    }

    [Fact]
    public async Task Cli_Generate_WritesTheDefinitionNextToTheDescription()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "docs"));
        string description = Path.Combine("docs", "order.flowbiz");
        Write(description, "FLOW Objednávka flow..order\n  Ověř zboží. step..check\n  Zaplať. step..payment\n");

        (int exitCode, string output, string error) = await RunAsync(null, "generate", description);

        string definition = Path.Combine("docs", "order.json");
        (exitCode, output.TrimEnd(), error).ShouldBe((0, definition, string.Empty));
        (await File.ReadAllTextAsync(Path.Combine(_directory, definition))).ShouldContain("Ověř zboží.");
    }

    [Fact]
    public async Task Cli_GenerateWithAnOutputFolder_WritesThere()
    {
        Write("order.flowbiz", "FLOW a flow..a\n  One. step..one\nFLOW b flow..b\n  Two. step..two\n");
        string folder = Path.Combine("out", "definitions");

        (int exitCode, string output, _) = await RunAsync(null, "generate", "order.flowbiz", "--output", folder);

        exitCode.ShouldBe(0);
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ShouldBe([Path.Combine(folder, "a.json"), Path.Combine(folder, "b.json")]);
        Directory.GetFiles(Path.Combine(_directory, folder)).Length.ShouldBe(2);
    }

    [Fact]
    public async Task Cli_GenerateWithTwoErrors_PrintsBothAndExitsWithOne()
    {
        Write("order.flowbiz", "FLOW a flow..a\n  Pack the item.\n  WAIT 2 days\n");

        (int exitCode, string output, _) = await RunAsync(null, "generate", "order.flowbiz");

        exitCode.ShouldBe(1);
        output.ReplaceLineEndings("\n").ShouldBe(
            "order.flowbiz:2:3: error FBS0031: Step has no id. Add a tag, for example 'step..pack-the-item'\n"
            + "order.flowbiz:3:3: error FBS0033: 'WAIT' cannot be generated into a definition yet\n");
    }

    [Fact]
    public async Task Cli_GenerateWithAMissingId_WritesNothingAndExitsWithOne()
    {
        Write("order.flowbiz", "FLOW a flow..a\n  One. step..one\n  Two.\n");

        (await RunAsync(null, "generate", "order.flowbiz")).ExitCode.ShouldBe(1);

        Directory.GetFiles(_directory).ShouldHaveSingleItem().ShouldEndWith("order.flowbiz");
    }

    [Fact]
    public async Task Cli_GenerateWithAnUnreadableFile_ExitsWithTwo()
    {
        (int exitCode, string output, string error) = await RunAsync(null, "generate", "missing.flowbiz");

        (exitCode, output).ShouldBe((2, string.Empty));
        error.TrimEnd().ShouldBe("flowbiz: File not found: missing.flowbiz");
    }

    [Fact]
    public async Task Cli_GenerateOverAnExistingDefinition_ExitsWithTwo()
    {
        Write("order.flowbiz", "FLOW a flow..order\n  One. step..one\n");
        Write("order.json", "mine");

        (int exitCode, string output, string error) = await RunAsync(null, "generate", "order.flowbiz");

        (exitCode, output).ShouldBe((2, string.Empty));
        error.TrimEnd().ShouldBe("flowbiz: order.json already exists and was not changed");
        (await File.ReadAllTextAsync(Path.Combine(_directory, "order.json"))).ShouldBe("mine");
    }

    [Fact]
    public async Task Cli_WithoutArguments_PrintsUsageAndExitsWithTwo()
    {
        (int exitCode, _, string error) = await RunAsync(null);

        exitCode.ShouldBe(2);
        error.ShouldContain("Usage:");
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string? input, params string[] args)
    {
        ProcessStartInfo start = new("dotnet", [Path.Combine(AppContext.BaseDirectory, "flowbiz.dll"), .. args])
        {
            WorkingDirectory = _directory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        using Process process = Process.Start(start).ShouldNotBeNull();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
        return (process.ExitCode, await output, await error);
    }

    private void Write(string name, string content)
    {
        File.WriteAllText(Path.Combine(_directory, name), content, new UTF8Encoding(false));
    }
}
