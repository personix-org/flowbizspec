using System.Collections.Frozen;

namespace FlowBizSpec.Parsing;

/// <summary>How each keyword is written.</summary>
internal static class Keywords
{
    private static readonly FrozenDictionary<KeywordEnum, string> Texts = new Dictionary<KeywordEnum, string>
    {
        [KeywordEnum.Flow] = "FLOW",
        [KeywordEnum.StartsWhen] = "STARTS WHEN",
        [KeywordEnum.If] = "IF",
        [KeywordEnum.ElseIf] = "ELSE IF",
        [KeywordEnum.Else] = "ELSE",
        [KeywordEnum.ForEach] = "FOR EACH",
        [KeywordEnum.While] = "WHILE",
        [KeywordEnum.Repeat] = "REPEAT",
        [KeywordEnum.Until] = "UNTIL",
        [KeywordEnum.InParallel] = "IN PARALLEL",
        [KeywordEnum.Branch] = "BRANCH",
        [KeywordEnum.WaitUntil] = "WAIT UNTIL",
        [KeywordEnum.Wait] = "WAIT",
        [KeywordEnum.OnTimeout] = "ON TIMEOUT",
        [KeywordEnum.Try] = "TRY",
        [KeywordEnum.OnFailure] = "ON FAILURE",
        [KeywordEnum.RunFlow] = "RUN FLOW",
        [KeywordEnum.Finish] = "FINISH",
        [KeywordEnum.Fail] = "FAIL",
    }.ToFrozenDictionary();

    /// <summary>Every keyword, those of two words first, so that <c>ELSE IF</c> is tried before <c>ELSE</c>.</summary>
    public static IReadOnlyList<KeywordEnum> LongestFirst { get; } =
        [.. Enum.GetValues<KeywordEnum>().OrderByDescending(keyword => WordsOf(keyword).Length)];

    /// <summary>The keyword in upper case.</summary>
    public static string TextOf(KeywordEnum keyword)
    {
        return Texts[keyword];
    }

    /// <summary>The words the keyword consists of.</summary>
    public static string[] WordsOf(KeywordEnum keyword)
    {
        return TextOf(keyword).Split(' ');
    }
}
