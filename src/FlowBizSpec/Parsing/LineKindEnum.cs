namespace FlowBizSpec.Parsing;

/// <summary>What a line is.</summary>
internal enum LineKindEnum
{
    /// <summary>Nothing but white space.</summary>
    Empty,

    /// <summary>Starts with two slashes and is not checked.</summary>
    Comment,

    /// <summary>One step in plain language.</summary>
    Sentence,

    /// <summary>Starts with a keyword.</summary>
    Keyword,

    /// <summary>Starts with a word in capitals that is not a keyword.</summary>
    UnknownKeyword,
}
