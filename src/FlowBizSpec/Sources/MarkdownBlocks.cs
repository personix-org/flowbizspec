using Markdig;
using Markdig.Helpers;
using Markdig.Syntax;

namespace FlowBizSpec.Sources;

/// <summary>Finds fenced code blocks in a Markdown document, also those inside lists and quotes.</summary>
internal static class MarkdownBlocks
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseYamlFrontMatter().Build();

    /// <summary>Returns the code blocks of one language in the order they are written.</summary>
    public static IReadOnlyList<SourceBlockModel> Extract(string markdown, string language)
    {
        string[] lines = TextLines.Split(markdown);
        return
        [
            .. Markdown.Parse(markdown, Pipeline)
                .Descendants<FencedCodeBlock>()
                .Where(block => string.Equals(block.Info, language, StringComparison.OrdinalIgnoreCase))
                .Select(block => ToSourceBlock(block, lines)),
        ];
    }

    private static SourceBlockModel ToSourceBlock(FencedCodeBlock block, string[] lines)
    {
        // Markdig counts lines from zero, the content starts on the line after the fence.
        int first = block.Line + 1;
        string[] content =
        [
            .. (block.Lines.Lines ?? []).Take(block.Lines.Count).Select((StringLine line) => line.Slice.ToString()),
        ];

        // The content of a line is its end, whatever precedes it belongs to the Markdown around the block.
        // A tab reaching past the fence is replaced by spaces, so such a line may even get longer.
        int[] offsets =
            [.. content.Select((text, index) => Math.Max(0, lines[first + index].Length - text.Length))];
        return new SourceBlockModel(
            string.Join('\n', content), first + 1, offsets.Any(offset => offset > 0) ? offsets : null);
    }
}
