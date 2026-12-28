using System.CommandLine;
using System.CommandLine.Parsing;
using System.Text;
using FlowBizSpec.Definitions;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Cli;

/// <summary>The <c>flowbiz</c> command line.</summary>
internal sealed class CliApplication
{
    /// <summary>No errors were found.</summary>
    public const int Success = 0;

    /// <summary>The description has errors.</summary>
    public const int ErrorsFound = 1;

    /// <summary>The command is wrong, the source cannot be read or the definition cannot be created.</summary>
    public const int CannotRun = 2;

    private const string StandardInputPath = "-";

    private readonly FlowBizChecker _checker;
    private readonly FlowBizGenerator _generator;
    private readonly Stream _input;
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    private readonly Argument<string> _path = new("path")
    {
        Description = "A .flowbiz or .md file, or - to read standard input.",
    };

    private readonly Option<SourceKindEnum> _kind = new("--kind")
    {
        Description = "What standard input contains. Files are recognised by their extension.",
        DefaultValueFactory = _ => SourceKindEnum.Flowbiz,
    };

    private readonly Argument<string> _description = new("path") { Description = "A .flowbiz or .md file." };

    private readonly Option<string?> _folder = new("--output")
    {
        Description = "Folder to create the definitions in. The default is the folder of the description.",
    };

    private readonly RootCommand _root = new("Checks FlowBizSpec descriptions and generates definitions from them.");

    /// <param name="checker">Runs the checks.</param>
    /// <param name="generator">Generates the definitions.</param>
    /// <param name="input">Standard input.</param>
    /// <param name="output">Standard output, receives errors found in descriptions and paths of new definitions.</param>
    /// <param name="error">Standard error, receives the reasons a command could not run.</param>
    public CliApplication(
        FlowBizChecker checker, FlowBizGenerator generator, Stream input, TextWriter output, TextWriter error)
    {
        _checker = checker;
        _generator = generator;
        _input = input;
        _output = output;
        _error = error;

        Command check = new("check", "Checks one file or standard input.") { _path, _kind };
        check.SetAction(CheckAsync);
        check.Validators.Add(RejectKindForFile);
        _root.Add(check);

        Command generate = new("generate", "Creates a JSON definition for each flow in a file.")
        {
            _description, _folder,
        };
        generate.SetAction(GenerateAsync);
        _root.Add(generate);
    }

    /// <summary>Runs the command and returns the exit code.</summary>
    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        ParseResult command = _root.Parse(args);
        if (command.Errors.Count > 0)
        {
            return await PrintUsageAsync(command, cancellationToken);
        }

        InvocationConfiguration configuration = new() { Output = _output, Error = _error };
        return await command.InvokeAsync(configuration, cancellationToken);
    }

    private async Task<int> PrintUsageAsync(ParseResult command, CancellationToken cancellationToken)
    {
        foreach (ParseError problem in command.Errors)
        {
            await _error.WriteLineAsync($"flowbiz: {problem.Message}");
        }

        await _error.WriteLineAsync();
        Command wrong = command.CommandResult.Command;
        string[] help = wrong == _root ? ["--help"] : [wrong.Name, "--help"];
        InvocationConfiguration configuration = new() { Output = _error, Error = _error };
        await _root.Parse(help).InvokeAsync(configuration, cancellationToken);
        return CannotRun;
    }

    private void RejectKindForFile(CommandResult result)
    {
        bool isKindGiven = result.GetResult(_kind) is { Implicit: false };
        if (isKindGiven && result.GetResult(_path)?.Tokens is [{ Value: not StandardInputPath }])
        {
            result.AddError("Option '--kind' can be used only with standard input.");
        }
    }

    private async Task<int> CheckAsync(ParseResult command, CancellationToken cancellationToken)
    {
        string path = command.GetRequiredValue(_path);
        bool isStandardInput = path == StandardInputPath;
        try
        {
            IReadOnlyList<DiagnosticModel> diagnostics = isStandardInput
                ? _checker.CheckText(await ReadInputAsync(cancellationToken), command.GetValue(_kind))
                : await _checker.CheckFileAsync(path, cancellationToken);
            DiagnosticPrinter.Print(
                diagnostics, isStandardInput ? DiagnosticPrinter.StandardInputName : path, _output);
            return diagnostics.Count == 0 ? Success : ErrorsFound;
        }
        catch (SourceReadException exception)
        {
            await _error.WriteLineAsync($"flowbiz: {exception.Message}");
            return CannotRun;
        }
    }

    private async Task<int> GenerateAsync(ParseResult command, CancellationToken cancellationToken)
    {
        string path = command.GetRequiredValue(_description);
        try
        {
            GenerationResultModel result =
                await _generator.GenerateFileAsync(path, command.GetValue(_folder), cancellationToken);
            DiagnosticPrinter.Print(result.Diagnostics, path, _output);
            foreach (string file in result.Files)
            {
                await _output.WriteLineAsync(file);
            }

            return result.Diagnostics.Count == 0 ? Success : ErrorsFound;
        }
        catch (Exception exception)
            when (exception is SourceReadException or DefinitionExistsException or DefinitionWriteException)
        {
            await _error.WriteLineAsync($"flowbiz: {exception.Message}");
            return CannotRun;
        }
    }

    private async Task<string> ReadInputAsync(CancellationToken cancellationToken)
    {
        UTF8Encoding strictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        using StreamReader reader = new(_input, strictUtf8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        try
        {
            return await reader.ReadToEndAsync(cancellationToken);
        }
        catch (DecoderFallbackException exception)
        {
            throw new SourceReadException("Text is not valid UTF-8", DiagnosticPrinter.StandardInputName, exception);
        }
    }
}
