using FlowBizSpec.Checking;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec;

/// <summary>Checks the syntax of FlowBizSpec descriptions.</summary>
/// <param name="sourceReader">Loads the files to check.</param>
public sealed class FlowBizChecker(ISourceReader sourceReader)
{
    /// <summary>Creates a checker that reads from disk.</summary>
    public FlowBizChecker() : this(new FileSourceReader())
    {
    }

    /// <summary>Checks a file and returns its errors sorted by line.</summary>
    /// <exception cref="SourceReadException">The file cannot be read.</exception>
    public async Task<IReadOnlyList<DiagnosticModel>> CheckFileAsync(
        string path, CancellationToken cancellationToken = default)
    {
        return CheckBlocks(await sourceReader.ReadAsync(path, cancellationToken));
    }

    /// <summary>Checks a text in memory and returns its errors sorted by line.</summary>
    public IReadOnlyList<DiagnosticModel> CheckText(string text, SourceKindEnum kind = SourceKindEnum.Flowbiz)
    {
        return CheckBlocks(FileSourceReader.ToBlocks(text, kind));
    }

    /// <summary>Checks the parsed lines of each description alone and returns all errors sorted by line.</summary>
    internal static IReadOnlyList<DiagnosticModel> CheckLines(IEnumerable<IReadOnlyList<LineModel>> blocks)
    {
        return Sort(
            blocks.SelectMany(
                lines => lines.SelectMany(line => line.Diagnostics).Concat(StructureChecker.Check(lines))));
    }

    /// <summary>Puts the errors in the order they are met in the source.</summary>
    internal static IReadOnlyList<DiagnosticModel> Sort(IEnumerable<DiagnosticModel> diagnostics)
    {
        return [.. diagnostics.OrderBy(diagnostic => diagnostic.Line).ThenBy(diagnostic => diagnostic.Column)];
    }

    private static IReadOnlyList<DiagnosticModel> CheckBlocks(IEnumerable<SourceBlockModel> blocks)
    {
        return CheckLines(blocks.Select(LineParser.Parse));
    }
}
