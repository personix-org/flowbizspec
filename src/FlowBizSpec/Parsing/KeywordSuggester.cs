namespace FlowBizSpec.Parsing;

/// <summary>Finds the keyword an author most likely meant.</summary>
internal static class KeywordSuggester
{
    private const int LargestDistance = 2;

    /// <summary>Returns the closest keyword, or null when none is similar.</summary>
    /// <param name="word">The unknown word.</param>
    /// <param name="nextWord">The word after it, which tells apart keywords sharing their first word.</param>
    public static string? Suggest(string word, string nextWord)
    {
        string[] keywords = [.. Keywords.LongestFirst.Select(Keywords.TextOf)];

        string? containing = keywords
            .Where(keyword => keyword.Split(' ').Contains(word))
            .MinBy(keyword => Distance($"{word} {nextWord.ToUpperInvariant()}", keyword));
        if (containing is not null)
        {
            return containing;
        }

        // Short words are only a few edits from anything, so they have to be closer.
        int allowed = Math.Min(LargestDistance, word.Length / 2);
        return keywords
            .Where(keyword => Distance(word, keyword) <= allowed)
            .MinBy(keyword => Distance(word, keyword));
    }

    /// <summary>Number of inserted, removed and replaced characters between two texts (Levenshtein).</summary>
    private static int Distance(string first, string second)
    {
        int[] previous = [.. Enumerable.Range(0, second.Length + 1)];
        for (int row = 1; row <= first.Length; row++)
        {
            int[] current = new int[second.Length + 1];
            current[0] = row;
            for (int column = 1; column <= second.Length; column++)
            {
                int replaced = previous[column - 1] + (first[row - 1] == second[column - 1] ? 0 : 1);
                current[column] = Math.Min(replaced, Math.Min(previous[column], current[column - 1]) + 1);
            }

            previous = current;
        }

        return previous[^1];
    }
}
