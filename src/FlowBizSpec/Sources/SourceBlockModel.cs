namespace FlowBizSpec.Sources;

/// <summary>One description and its place in the source.</summary>
/// <param name="Text">Text of the description.</param>
/// <param name="FirstLine">Line of the source the text starts on, counted from one.</param>
/// <param name="ColumnOffsets">
/// Characters removed from the start of each line, for a code block indented in Markdown. Null when there are none.
/// </param>
public sealed record SourceBlockModel(string Text, int FirstLine, IReadOnlyList<int>? ColumnOffsets = null);
