using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;

namespace FlowBizSpec.Checking;

/// <summary>Checks how the lines of one description fit together.</summary>
/// <remarks>
/// A line with wrong indentation or an unknown keyword was already reported by the parser. Its place or meaning
/// is uncertain, so it neither breaks a pair of keywords around it nor causes an empty block. The place of a line
/// with wrong indentation and of the lines directly under it is not checked.
/// </remarks>
internal static class StructureChecker
{
    /// <summary>Returns the errors in nesting, keyword pairs and empty blocks.</summary>
    public static IReadOnlyList<DiagnosticModel> Check(IReadOnlyList<LineModel> lines)
    {
        LineModel[] content =
            [.. lines.Where(line => line.Kind is not (LineKindEnum.Empty or LineKindEnum.Comment))];
        List<DiagnosticModel> diagnostics = [];

        CheckBlock(BuildTree(content, diagnostics), diagnostics);
        CheckEmptyBlocks(content, diagnostics);
        return diagnostics;
    }

    private static LineNode BuildTree(LineModel[] content, List<DiagnosticModel> diagnostics)
    {
        LineNode root = new(null, -1);
        Stack<LineNode> open = new([root]);
        foreach (LineModel line in content)
        {
            while (open.Peek().Level >= line.Level)
            {
                open.Pop().HasUncertainEnd = line.HasInvalidIndentation;
            }

            LineNode parent = open.Peek();
            if (FindNestingProblem(parent, line) is { } problem)
            {
                diagnostics.Add(Error(DiagnosticCodes.InvalidIndentation, line, problem));
            }

            LineNode node = new(line, line.Level);
            parent.Children.Add(node);
            open.Push(node);
        }

        return root;
    }

    private static string? FindNestingProblem(LineNode parent, LineModel line)
    {
        // Lines of one block share their indentation, so the first of them reports it for all.
        bool isReported = parent.Children.Count > 0 && parent.Children[^1].Level == line.Level;
        if (isReported || line.HasInvalidIndentation || parent.Line is { HasInvalidIndentation: true })
        {
            return null;
        }

        if (parent.Line is { } parentLine && !CanHaveBlock(parentLine))
        {
            string name = parentLine.Keyword is { } keyword ? Keywords.TextOf(keyword) : "A sentence";
            return $"{name} cannot have a block";
        }

        return line.Level > parent.Level + 1 ? "Indented by more than one level" : null;
    }

    private static void CheckBlock(LineNode parent, List<DiagnosticModel> diagnostics)
    {
        // A block that must not exist is one error, its lines have no meaningful place to check.
        bool isPlaceKnown =
            parent.Line is null || (CanHaveBlock(parent.Line) && !parent.Line.HasInvalidIndentation);
        for (int index = 0; index < parent.Children.Count; index++)
        {
            LineNode node = parent.Children[index];
            if (isPlaceKnown && !node.Line!.HasInvalidIndentation && FindPlacementProblem(parent, index) is { } problem)
            {
                diagnostics.Add(Error(DiagnosticCodes.MissingCounterpart, node.Line, problem));
            }

            CheckBlock(node, diagnostics);
        }
    }

    private static string? FindPlacementProblem(LineNode parent, int index)
    {
        LineModel line = parent.Children[index].Line!;
        IEnumerable<LineModel> before = parent.Children.Take(index).Reverse().Select(node => node.Line!);
        IEnumerable<LineModel> after = parent.Children.Skip(index + 1).Select(node => node.Line!);
        KeywordEnum? parentKeyword = parent.Line?.Keyword;

        if (parentKeyword is KeywordEnum.InParallel
            && line.Keyword is not KeywordEnum.Branch
            && line.Kind is not LineKindEnum.UnknownKeyword)
        {
            return "Only BRANCH is allowed directly under IN PARALLEL";
        }

        return line.Keyword switch
        {
            KeywordEnum.Branch when parentKeyword is not KeywordEnum.InParallel
                && parent.Line?.Kind is not LineKindEnum.UnknownKeyword => "BRANCH outside IN PARALLEL",
            KeywordEnum.StartsWhen when parentKeyword is not KeywordEnum.Flow
                && parent.Line?.Kind is not LineKindEnum.UnknownKeyword =>
                "STARTS WHEN is allowed only directly under FLOW",
            KeywordEnum.ElseIf or KeywordEnum.Else when IsDirectlyAfterElse(before) =>
                $"{Keywords.TextOf(line.Keyword.Value)} after ELSE",
            KeywordEnum.ElseIf or KeywordEnum.Else when !IsNextTo(before, KeywordEnum.If, KeywordEnum.ElseIf) =>
                $"{Keywords.TextOf(line.Keyword.Value)} without a preceding IF",
            KeywordEnum.Until when !IsNextTo(before, KeywordEnum.Repeat) => "UNTIL without a preceding REPEAT",
            KeywordEnum.Repeat when !IsNextTo(after, KeywordEnum.Until)
                && !(parent.HasUncertainEnd && after.All(next => next.HasInvalidIndentation)) =>
                "REPEAT without UNTIL",
            KeywordEnum.OnTimeout when !IsNextTo(before, KeywordEnum.WaitUntil) =>
                "ON TIMEOUT without a preceding WAIT UNTIL",
            KeywordEnum.OnFailure when !IsNextTo(before, KeywordEnum.Try) => "ON FAILURE without a preceding TRY",
            _ => null,
        };
    }

    private static bool IsDirectlyAfterElse(IEnumerable<LineModel> before)
    {
        return before.FirstOrDefault(line => !line.HasInvalidIndentation)?.Keyword is KeywordEnum.Else;
    }

    /// <summary>Looks for one of the keywords on the nearest line whose place and meaning are certain.</summary>
    private static bool IsNextTo(IEnumerable<LineModel> neighbours, params KeywordEnum[] expected)
    {
        foreach (LineModel neighbour in neighbours)
        {
            if (neighbour.Keyword is { } keyword && expected.Contains(keyword))
            {
                return true;
            }

            if (neighbour.Kind is LineKindEnum.UnknownKeyword)
            {
                return true;
            }

            if (!neighbour.HasInvalidIndentation)
            {
                return false;
            }
        }

        return false;
    }

    private static void CheckEmptyBlocks(LineModel[] content, List<DiagnosticModel> diagnostics)
    {
        for (int index = 0; index < content.Length; index++)
        {
            LineModel line = content[index];
            LineModel? next = index + 1 < content.Length ? content[index + 1] : null;
            bool hasBlock = next is not null && (next.Level > line.Level || next.HasInvalidIndentation);
            if (line.Keyword is { } keyword && OpensBlock(keyword) && !hasBlock)
            {
                diagnostics.Add(
                    Error(DiagnosticCodes.EmptyBlock, line, $"Empty block after {Keywords.TextOf(keyword)}"));
            }
        }
    }

    private static bool CanHaveBlock(LineModel line)
    {
        return line.Kind is LineKindEnum.UnknownKeyword || (line.Keyword is { } keyword && OpensBlock(keyword));
    }

    private static bool OpensBlock(KeywordEnum keyword)
    {
        return keyword is KeywordEnum.Flow
            or KeywordEnum.If
            or KeywordEnum.ElseIf
            or KeywordEnum.Else
            or KeywordEnum.ForEach
            or KeywordEnum.While
            or KeywordEnum.Repeat
            or KeywordEnum.InParallel
            or KeywordEnum.Branch
            or KeywordEnum.OnTimeout
            or KeywordEnum.Try
            or KeywordEnum.OnFailure;
    }

    private static DiagnosticModel Error(string code, LineModel line, string message)
    {
        return new DiagnosticModel(code, line.Line, line.Column, message);
    }
}
