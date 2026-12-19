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
}
