namespace FlowBizSpec.Parsing;

/// <summary>Nests the lines of a description by their indentation.</summary>
internal static class LineTree
{
    /// <summary>Returns the root over the top-level lines. Empty lines and comments are left out.</summary>
    public static LineNode Build(IEnumerable<LineModel> lines)
    {
        LineNode root = new(null, -1);
        Stack<LineNode> open = new([root]);
        foreach (LineModel line in lines.Where(line => line.Kind is not (LineKindEnum.Empty or LineKindEnum.Comment)))
        {
            while (open.Peek().Level >= line.Level)
            {
                open.Pop().HasUncertainEnd = line.HasInvalidIndentation;
            }

            LineNode node = new(line, line.Level);
            open.Peek().Children.Add(node);
            open.Push(node);
        }

        return root;
    }
}
