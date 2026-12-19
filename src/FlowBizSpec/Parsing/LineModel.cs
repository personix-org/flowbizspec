using FlowBizSpec.Diagnostics;

namespace FlowBizSpec.Parsing;

/// <summary>One parsed line of a description.</summary>
internal sealed record LineModel
{
    /// <summary>What the line is.</summary>
    public required LineKindEnum Kind { get; init; }

    /// <summary>Line in the source, counted from one.</summary>
    public required int Line { get; init; }

    /// <summary>Column the content starts on, counted from one.</summary>
    public int Column { get; init; } = 1;

    /// <summary>Nesting level, two spaces each. Wrong indentation is rounded down.</summary>
    public int Level { get; init; }

    /// <summary>The indentation itself is wrong, so <see cref="Level"/> is only an estimate.</summary>
    public bool HasInvalidIndentation { get; init; }

    /// <summary>The keyword, when <see cref="Kind"/> is <see cref="LineKindEnum.Keyword"/>.</summary>
    public KeywordEnum? Keyword { get; init; }

    /// <summary>The text without the keyword and the tags.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>Valid tags in the order they are written.</summary>
    public IReadOnlyList<TagModel> Tags { get; init; } = [];

    /// <summary>Errors visible from this line alone, sorted by column.</summary>
    public IReadOnlyList<DiagnosticModel> Diagnostics { get; init; } = [];
}
