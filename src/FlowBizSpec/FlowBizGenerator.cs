using FlowBizSpec.Definitions;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Graph;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec;

/// <summary>Generates skeletons of definitions from FlowBizSpec descriptions.</summary>
public sealed class FlowBizGenerator
{
    private readonly ISourceReader _sourceReader;
    private readonly IDefinitionWriter _definitionWriter;

    /// <summary>Creates a generator that reads from disk and writes JSON definitions to disk.</summary>
    public FlowBizGenerator() : this(new FileSourceReader(), new JsonDefinitionWriter())
    {
    }

    /// <param name="sourceReader">Loads the description.</param>
    /// <param name="definitionWriter">Stores the definitions.</param>
    internal FlowBizGenerator(ISourceReader sourceReader, IDefinitionWriter definitionWriter)
    {
        _sourceReader = sourceReader;
        _definitionWriter = definitionWriter;
    }

    /// <summary>Creates one definition for each flow in the file. With any error in the file it creates none.</summary>
    /// <param name="path">A <c>.flowbiz</c> or <c>.md</c> file.</param>
    /// <param name="folder">Where to create the definitions, next to the description when null.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <exception cref="SourceReadException">The file cannot be read.</exception>
    /// <exception cref="DefinitionExistsException">One of the definitions already exists.</exception>
    /// <exception cref="DefinitionWriteException">The definitions cannot be stored.</exception>
    public async Task<GenerationResultModel> GenerateFileAsync(
        string path, string? folder = null, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SourceBlockModel> blocks = await _sourceReader.ReadAsync(path, cancellationToken);
        LineModel[][] lines = [.. blocks.Select(block => LineParser.Parse(block).ToArray())];

        IReadOnlyList<DiagnosticModel> syntaxErrors = FlowBizChecker.CheckLines(lines);
        if (syntaxErrors.Count > 0)
        {
            return new GenerationResultModel(syntaxErrors, []);
        }

        GraphResultModel result = GraphBuilder.Build([.. lines.SelectMany(block => block)]);
        if (result.Diagnostics.Count > 0)
        {
            return new GenerationResultModel(FlowBizChecker.Sort(result.Diagnostics), []);
        }

        string target = folder ?? Path.GetDirectoryName(path) ?? string.Empty;
        return new GenerationResultModel([], await _definitionWriter.WriteAsync(result.Graphs, target, cancellationToken));
    }
}
