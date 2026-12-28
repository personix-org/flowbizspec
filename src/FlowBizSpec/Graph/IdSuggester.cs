using System.Text;
using System.Text.RegularExpressions;

namespace FlowBizSpec.Graph;

/// <summary>Makes an id out of the words of a line, so that the author has something to copy.</summary>
internal static partial class IdSuggester
{
    private const int MaximumWords = 6;

    /// <summary>Joins the first words of the text by hyphens. A text without words gives the fallback.</summary>
    /// <param name="text">The words of the line.</param>
    /// <param name="fallback">Used when the text has no words, for example the keyword of the line.</param>
    /// <param name="isTaken">Says whether an id is used already, a number is then added to it.</param>
    public static string Suggest(string text, string fallback, Func<string, bool> isTaken)
    {
        string id = Join(text);
        id = id.Length > 0 ? id : Join(fallback);
        string candidate = id;
        for (int number = 2; isTaken(candidate); number++)
        {
            candidate = $"{id}-{number}";
        }

        return candidate;
    }

    private static string Join(string text)
    {
        IEnumerable<string> words = Word().Matches(text.Normalize(NormalizationForm.FormC))
            .Take(MaximumWords)
            .Select(match => match.Value.ToLowerInvariant());
        return string.Join('-', words);
    }

    [GeneratedRegex(@"[\p{L}\p{Nd}][\p{L}\p{Nd}\p{Mn}\p{Mc}]*")]
    private static partial Regex Word();
}
