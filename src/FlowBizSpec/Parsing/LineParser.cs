using System.Globalization;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Parsing;

/// <summary>Splits a description into lines and each line into indentation, keyword, text and tags.</summary>
internal static class LineParser
{
    private const int SpacesPerLevel = 2;

    private const string CommentStart = "//";

    /// <summary>Makes a line a sentence and is not part of it.</summary>
    private const char SentenceMark = '_';

    private const string PunctuationAfterKeyword = ".,:;!?";

    private const string WordJoiners = "-_";

    private const string Apostrophes = "'’";

    /// <summary>Parses every line of the block. An error on one line does not stop the others.</summary>
    public static IReadOnlyList<LineModel> Parse(SourceBlockModel block)
    {
        return
        [
            .. TextLines.Split(block.Text)
                .Select((text, index) => ParseLine(text, block.FirstLine + index, block.ColumnOffsets?[index] ?? 0)),
        ];
    }

    private static LineModel ParseLine(string text, int line, int columnOffset)
    {
        string content = text.TrimStart();
        if (content.Length == 0)
        {
            return new LineModel { Kind = LineKindEnum.Empty, Line = line };
        }

        string indentation = text[..^content.Length];
        int column = columnOffset + indentation.Length + 1;
        if (content.StartsWith(CommentStart, StringComparison.Ordinal))
        {
            return new LineModel { Kind = LineKindEnum.Comment, Line = line, Column = column };
        }

        List<DiagnosticModel> diagnostics = [];
        DiagnosticModel? indentationProblem = FindIndentationProblem(indentation, line, columnOffset);
        if (indentationProblem is not null)
        {
            diagnostics.Add(indentationProblem);
        }

        (List<WordModel> words, List<TagModel> tags) = SplitTags(SplitWords(content, column), line, diagnostics);
        LineModel parsed = new()
        {
            Kind = LineKindEnum.Sentence,
            Line = line,
            Column = column,
            Level = indentation.Sum(character => character == '\t' ? SpacesPerLevel : 1) / SpacesPerLevel,
            HasInvalidIndentation = indentationProblem is not null,
            Tags = tags,
            Diagnostics = diagnostics,
        };

        if (words.Count == 0)
        {
            return parsed;
        }

        if (words[0].Text[0] == SentenceMark)
        {
            return parsed with { Text = JoinWords(words)[1..].TrimStart() };
        }

        if (FindKeyword(words) is { } found)
        {
            return parsed with { Kind = LineKindEnum.Keyword, Keyword = found.Keyword, Text = found.Text };
        }

        if (FindUnknownKeyword(words) is { } unknown)
        {
            DiagnosticModel problem = new(
                DiagnosticCodes.UnknownKeyword, line, words[0].Column, DescribeUnknown(unknown, words));
            return parsed with
            {
                Kind = LineKindEnum.UnknownKeyword,
                Text = JoinWords(words),
                Diagnostics = [.. diagnostics.Append(problem).OrderBy(diagnostic => diagnostic.Column)],
            };
        }

        return parsed with { Text = JoinWords(words) };
    }

    private static DiagnosticModel? FindIndentationProblem(string indentation, int line, int columnOffset)
    {
        int tab = indentation.IndexOf('\t');
        if (tab >= 0)
        {
            return new DiagnosticModel(
                DiagnosticCodes.TabIndentation, line, columnOffset + tab + 1, "Tab used for indentation");
        }

        int other = indentation.AsSpan().IndexOfAnyExcept(' ');
        if (other >= 0)
        {
            return new DiagnosticModel(
                DiagnosticCodes.InvalidIndentation,
                line,
                columnOffset + other + 1,
                $"Indentation contains the character U+{(int)indentation[other]:X4}, only spaces are allowed");
        }

        return indentation.Length % SpacesPerLevel == 0
            ? null
            : new DiagnosticModel(
                DiagnosticCodes.InvalidIndentation,
                line,
                columnOffset + 1,
                $"Indentation of {indentation.Length} spaces is not a multiple of {SpacesPerLevel}");
    }

    private static IEnumerable<WordModel> SplitWords(string content, int column)
    {
        int start = 0;
        for (int index = 0; index <= content.Length; index++)
        {
            if (index < content.Length && !char.IsWhiteSpace(content[index]))
            {
                continue;
            }

            if (index > start)
            {
                yield return new WordModel(content[start..index], column + start);
            }

            start = index + 1;
        }
    }

    private static (List<WordModel> Words, List<TagModel> Tags) SplitTags(
        IEnumerable<WordModel> all, int line, List<DiagnosticModel> diagnostics)
    {
        List<WordModel> words = [];
        List<TagModel> tags = [];
        foreach (WordModel word in all)
        {
            if (!TagParser.IsTag(word.Text))
            {
                words.Add(word);
                continue;
            }

            (TagModel? tag, string? reason) = TagParser.Parse(word);
            if (tag is null)
            {
                diagnostics.Add(
                    new DiagnosticModel(
                        DiagnosticCodes.InvalidTag, line, word.Column, $"Invalid tag '{word.Text}': {reason}"));
                continue;
            }

            tags.Add(tag);
        }

        return (words, tags);
    }

    private static (KeywordEnum Keyword, string Text)? FindKeyword(List<WordModel> words)
    {
        foreach (KeywordEnum keyword in Keywords.LongestFirst)
        {
            string[] expected = Keywords.WordsOf(keyword);
            if (words.Count < expected.Length)
            {
                continue;
            }

            // Only the last word of a keyword may be followed by punctuation.
            string last = words[expected.Length - 1].Text;
            string lastWord = LeadingWord(last);
            bool matches = words.Take(expected.Length - 1).Select(word => word.Text).Append(lastWord)
                .SequenceEqual(expected, StringComparer.OrdinalIgnoreCase);
            if (matches)
            {
                IEnumerable<string> rest = words.Skip(expected.Length).Select(word => word.Text)
                    .Prepend(last[lastWord.Length..].TrimStart(PunctuationAfterKeyword.ToCharArray()));
                return (keyword, string.Join(' ', rest).TrimStart());
            }
        }

        return null;
    }

    private static string? FindUnknownKeyword(List<WordModel> words)
    {
        // Parts joined by a hyphen or an underscore are one word, so ELSE_IF is a misspelled keyword.
        string text = words[0].Text;
        string word = string.Concat(
            text.TakeWhile(character => IsLetterOrAccent(character) || WordJoiners.Contains(character)));
        if (word.Length < text.Length && ContinuesWord(text[word.Length]))
        {
            return null;
        }

        return word.Count(char.IsLetter) >= 2 && word.Where(char.IsLetter).All(char.IsUpper) ? word : null;
    }

    private static string DescribeUnknown(string word, List<WordModel> words)
    {
        string nextWord = words.Count > 1 ? words[1].Text : string.Empty;
        string? suggestion = KeywordSuggester.Suggest(word, nextWord);
        return suggestion is null
            ? $"Unknown keyword '{word}'"
            : $"Unknown keyword '{word}', did you mean '{suggestion}'?";
    }

    /// <summary>Returns the letters a text starts with, or nothing when the word goes on with other characters.</summary>
    private static string LeadingWord(string text)
    {
        string word = string.Concat(text.TakeWhile(IsLetterOrAccent));
        return word.Length < text.Length && ContinuesWord(text[word.Length]) ? string.Empty : word;
    }

    /// <summary>The character belongs to the word before it, so <c>Try-out</c> is not the keyword <c>TRY</c>.</summary>
    private static bool ContinuesWord(char character)
    {
        return char.IsDigit(character) || WordJoiners.Contains(character) || Apostrophes.Contains(character);
    }

    private static bool IsLetterOrAccent(char character)
    {
        return char.IsLetter(character)
            || char.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }

    private static string JoinWords(IEnumerable<WordModel> words)
    {
        return string.Join(' ', words.Select(word => word.Text));
    }
}
