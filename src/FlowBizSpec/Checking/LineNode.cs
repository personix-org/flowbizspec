using FlowBizSpec.Parsing;

namespace FlowBizSpec.Checking;

/// <summary>A line with the lines nested under it.</summary>
/// <param name="line">The line, null for the root that holds the top-level lines.</param>
/// <param name="level">Nesting level of the line.</param>
internal sealed class LineNode(LineModel? line, int level)
{
    /// <summary>The line, null for the root.</summary>
    public LineModel? Line { get; } = line;

    /// <summary>Nesting level of the line.</summary>
    public int Level { get; } = level;

    /// <summary>The block ended with a line of wrong indentation, so the block may in fact go on.</summary>
    public bool HasUncertainEnd { get; set; }

    /// <summary>Lines of its block in the order they are written.</summary>
    public List<LineNode> Children { get; } = [];
}
