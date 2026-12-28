namespace FlowBizSpec.Diagnostics;

/// <summary>Stable codes of the errors the checks report.</summary>
public static class DiagnosticCodes
{
    /// <summary>A tab is used for indentation.</summary>
    public const string TabIndentation = "FBS0001";

    /// <summary>The indentation does not fit the structure of the description.</summary>
    public const string InvalidIndentation = "FBS0002";

    /// <summary>A line starts with a word in capitals that is not a keyword.</summary>
    public const string UnknownKeyword = "FBS0003";

    /// <summary>The key or the value of a tag is malformed.</summary>
    public const string InvalidTag = "FBS0005";

    /// <summary>A keyword stands without the keyword it belongs to.</summary>
    public const string MissingCounterpart = "FBS0010";

    /// <summary>A keyword that opens a block has nothing in it.</summary>
    public const string EmptyBlock = "FBS0011";

    /// <summary>Nothing says which flow this is, so a definition cannot be generated.</summary>
    public const string MissingFlowId = "FBS0030";

    /// <summary>A step has no id, so a definition cannot be generated.</summary>
    public const string MissingStepId = "FBS0031";

    /// <summary>An id is used twice, or something has two of them.</summary>
    public const string DuplicateId = "FBS0032";

    /// <summary>The language knows it, a definition does not yet.</summary>
    public const string NotSupportedYet = "FBS0033";

    /// <summary>The flow ends before it gets to the step.</summary>
    public const string UnreachableStep = "FBS0034";

    /// <summary>There is nothing a definition could be generated from, for example a condition has no text.</summary>
    public const string MissingContent = "FBS0035";

    /// <summary>A definition has no place for it, so it would be left out without anyone noticing.</summary>
    public const string LostContent = "FBS0036";
}
