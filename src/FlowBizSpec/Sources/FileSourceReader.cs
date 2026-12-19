using System.Text;

namespace FlowBizSpec.Sources;

/// <summary>Reads descriptions from <c>.flowbiz</c> and <c>.md</c> files.</summary>
public sealed class FileSourceReader : ISourceReader
{
    private const string FlowbizLanguage = "flowbiz";

    private static readonly UTF8Encoding StrictUtf8 =
        new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <inheritdoc />
    public async Task<IReadOnlyList<SourceBlockModel>> ReadAsync(
        string path, CancellationToken cancellationToken = default)
    {
        SourceKindEnum kind = KindOf(path);
        string text = await ReadTextAsync(path, cancellationToken);
        return ToBlocks(text, kind);
    }

    /// <summary>Returns the <c>flowbiz</c> code blocks of a Markdown document.</summary>
    public static IReadOnlyList<SourceBlockModel> ExtractFlowbizBlocks(string markdown)
    {
        return MarkdownBlocks.Extract(markdown, FlowbizLanguage);
    }

    /// <summary>Returns the descriptions in a text that is already in memory.</summary>
    internal static IReadOnlyList<SourceBlockModel> ToBlocks(string text, SourceKindEnum kind)
    {
        string content = text.TrimStart('\uFEFF');
        return kind == SourceKindEnum.Markdown
            ? ExtractFlowbizBlocks(content)
            : [new SourceBlockModel(content, FirstLine: 1)];
    }

    private static SourceKindEnum KindOf(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".flowbiz" => SourceKindEnum.Flowbiz,
            ".md" => SourceKindEnum.Markdown,
            _ => throw new SourceReadException("Unknown file type, expected .flowbiz or .md", path),
        };
    }

    private static async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            return StrictUtf8.GetString(await File.ReadAllBytesAsync(path, cancellationToken));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new SourceReadException("File not found", path, exception);
        }
        catch (DecoderFallbackException exception)
        {
            throw new SourceReadException("File is not valid UTF-8", path, exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SourceReadException("File cannot be read", path, exception);
        }
    }
}
