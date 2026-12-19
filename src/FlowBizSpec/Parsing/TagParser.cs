using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace FlowBizSpec.Parsing;

/// <summary>Recognises tags and says what is wrong with the malformed ones.</summary>
internal static class TagParser
{
    private const string Separator = "..";

    private const string WebAddressMark = "://";

    /// <summary>Punctuation that may surround an ellipsis in a sentence.</summary>
    private const string SentencePunctuation = ".,:;!?\"'()[]“”„‘’«»…";

    private static readonly FrozenSet<string> StandardKeys =
        FrozenSet.Create(StringComparer.OrdinalIgnoreCase, "flow", "step", "actor", "input", "output");

    /// <summary>
    /// A tag has something on both sides of the two dots, an ellipsis does not. Dots inside a web address belong
    /// to the address.
    /// </summary>
    public static bool IsTag(string word)
    {
        int separator = word.IndexOf(Separator, StringComparison.Ordinal);
        return separator > 0
            && !word[..separator].Contains(WebAddressMark, StringComparison.Ordinal)
            && word[..separator].Trim(SentencePunctuation.ToCharArray()).Length > 0
            && word[(separator + Separator.Length)..].Trim(SentencePunctuation.ToCharArray()).Length > 0;
    }

    /// <summary>Parses a word for which <see cref="IsTag"/> holds. Exactly one of the results is null.</summary>
    public static (TagModel? Tag, string? Reason) Parse(WordModel word)
    {
        int separator = word.Text.IndexOf(Separator, StringComparison.Ordinal);
        string key = word.Text[..separator];
        string value = word.Text[(separator + Separator.Length)..];

        string? reason = FindProblem("key", key, Rune.IsLetter) ?? FindProblem("value", value, Rune.IsLetterOrDigit);
        if (reason is not null)
        {
            return (null, reason);
        }

        TagKindEnum kind = StandardKeys.Contains(key) ? TagKindEnum.Standard : TagKindEnum.Custom;
        return (new TagModel(key, value, kind, word.Column), null);
    }

    private static string? FindProblem(string part, string text, Func<Rune, bool> isAllowedFirst)
    {
        // Composed form, so that an accent stored as a separate character belongs to its letter.
        // Enumerating the runes first replaces halves of surrogate pairs, which cannot be normalized.
        string wellFormed = string.Concat(text.EnumerateRunes());
        Rune[] characters = [.. wellFormed.Normalize(NormalizationForm.FormC).EnumerateRunes()];
        if (!isAllowedFirst(characters[0]))
        {
            return $"{part} starts with '{characters[0]}'";
        }

        for (int index = 1; index < characters.Length; index++)
        {
            Rune character = characters[index];
            if (IsInsideWord(character))
            {
                continue;
            }

            if (!IsSeparator(character))
            {
                return $"{part} contains '{character}'";
            }

            if (index == characters.Length - 1)
            {
                return $"{part} ends with '{character}'";
            }

            if (IsSeparator(characters[index + 1]))
            {
                return $"{part} contains '{character}{characters[index + 1]}'";
            }
        }

        return null;
    }

    private static bool IsInsideWord(Rune character)
    {
        return Rune.IsLetterOrDigit(character)
            || Rune.GetUnicodeCategory(character)
                is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }

    private static bool IsSeparator(Rune character)
    {
        return character.Value is '-' or '.';
    }
}
