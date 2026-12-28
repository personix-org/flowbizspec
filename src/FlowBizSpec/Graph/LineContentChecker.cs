using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;

namespace FlowBizSpec.Graph;

/// <summary>Checks that a line says all a definition needs and nothing the definition would lose.</summary>
internal static class LineContentChecker
{
    /// <summary>Returns the errors of one line of a flow.</summary>
    public static IEnumerable<DiagnosticModel> Check(LineModel line)
    {
        if (line.Text.Length == 0 && FindMissing(line.Keyword) is { } missing)
        {
            yield return new DiagnosticModel(DiagnosticCodes.MissingContent, line.Line, line.Column, missing);
        }

        if (line.Text.Length > 0 && line.Keyword is KeywordEnum.Else)
        {
            yield return new DiagnosticModel(
                DiagnosticCodes.LostContent,
                line.Line,
                line.Column,
                "The text after 'ELSE' would be lost. Use 'ELSE IF' for another condition");
        }

        foreach (TagModel tag in line.Tags)
        {
            if (FindWhereItBelongs(tag, line.Keyword) is { } place)
            {
                yield return new DiagnosticModel(
                    DiagnosticCodes.LostContent,
                    line.Line,
                    tag.Column,
                    $"'{tag.Key}..{tag.Value}' would be lost, only {place}");
            }
        }
    }

    private static string? FindMissing(KeywordEnum? keyword)
    {
        return keyword switch
        {
            null => "There are only tags, a step has to be described by a sentence",
            KeywordEnum.If or KeywordEnum.ElseIf or KeywordEnum.While or KeywordEnum.Until =>
                $"'{Keywords.TextOf(keyword.Value)}' has no condition",
            KeywordEnum.ForEach => "'FOR EACH' has no list",
            KeywordEnum.RunFlow => "'RUN FLOW' has no name",
            _ => null,
        };
    }

    private static string? FindWhereItBelongs(TagModel tag, KeywordEnum? keyword)
    {
        if (IdRegister.IsOfKey(tag, IdRegister.FlowKey))
        {
            return keyword is KeywordEnum.Flow or KeywordEnum.RunFlow ? null : "FLOW and RUN FLOW have a flow id";
        }

        // TRY, waiting and FAIL are reported as not supported, their ids need no error of their own.
        bool canHaveStepId = keyword is null
            or KeywordEnum.RunFlow or KeywordEnum.ForEach or KeywordEnum.While or KeywordEnum.Repeat
            or KeywordEnum.Try or KeywordEnum.Wait or KeywordEnum.WaitUntil or KeywordEnum.Fail;
        return canHaveStepId || !IdRegister.IsOfKey(tag, IdRegister.StepKey)
            ? null
            : "a sentence, a loop and RUN FLOW have a step id";
    }
}
