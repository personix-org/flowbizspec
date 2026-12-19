using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Parsing;

public sealed class LineParserTests
{
    [Fact]
    public void LineParser_WithAKeywordLine_SplitsKeywordTextAndTags()
    {
        LineModel line = ParseLine("FLOW Order fulfillment flow..order actor..eshop");

        line.Kind.ShouldBe(LineKindEnum.Keyword);
        line.Keyword.ShouldBe(KeywordEnum.Flow);
        line.Text.ShouldBe("Order fulfillment");
        line.Tags.Select(tag => (tag.Key, tag.Value, tag.Column))
            .ShouldBe([("flow", "order", 24), ("actor", "eshop", 36)]);
        line.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("FLOW x", nameof(KeywordEnum.Flow))]
    [InlineData("STARTS WHEN x", nameof(KeywordEnum.StartsWhen))]
    [InlineData("IF x", nameof(KeywordEnum.If))]
    [InlineData("ELSE IF x", nameof(KeywordEnum.ElseIf))]
    [InlineData("ELSE", nameof(KeywordEnum.Else))]
    [InlineData("FOR EACH x", nameof(KeywordEnum.ForEach))]
    [InlineData("WHILE x", nameof(KeywordEnum.While))]
    [InlineData("REPEAT", nameof(KeywordEnum.Repeat))]
    [InlineData("UNTIL x", nameof(KeywordEnum.Until))]
    [InlineData("IN PARALLEL", nameof(KeywordEnum.InParallel))]
    [InlineData("BRANCH x", nameof(KeywordEnum.Branch))]
    [InlineData("WAIT UNTIL x", nameof(KeywordEnum.WaitUntil))]
    [InlineData("WAIT x", nameof(KeywordEnum.Wait))]
    [InlineData("ON TIMEOUT", nameof(KeywordEnum.OnTimeout))]
    [InlineData("TRY", nameof(KeywordEnum.Try))]
    [InlineData("ON FAILURE", nameof(KeywordEnum.OnFailure))]
    [InlineData("RUN FLOW x", nameof(KeywordEnum.RunFlow))]
    [InlineData("FINISH", nameof(KeywordEnum.Finish))]
    [InlineData("FAIL x", nameof(KeywordEnum.Fail))]
    public void LineParser_RecognisesEveryKeyword(string text, string expected)
    {
        LineModel line = ParseLine(text);

        line.Keyword.ToString().ShouldBe(expected);
        line.Text.ShouldBe(text.EndsWith('x') ? "x" : string.Empty);
        line.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("ELSE IF one item is missing", nameof(KeywordEnum.ElseIf), "one item is missing")]
    [InlineData("WAIT UNTIL the carrier confirms AT MOST 2 days", nameof(KeywordEnum.WaitUntil), "the carrier confirms AT MOST 2 days")]
    [InlineData("WAIT   UNTIL pickup", nameof(KeywordEnum.WaitUntil), "pickup")]
    public void LineParser_WithTwoWordKeywords_RecognisesThemBeforeOneWordKeywords(
        string text, string expected, string expectedText)
    {
        LineModel line = ParseLine(text);

        line.Keyword.ToString().ShouldBe(expected);
        line.Text.ShouldBe(expectedText);
    }

    [Fact]
    public void LineParser_WithACommentLine_SkipsItInTheChecks()
    {
        LineModel line = ParseLine("\t // WHEN actor..-jana");

        line.Kind.ShouldBe(LineKindEnum.Comment);
        line.Tags.ShouldBeEmpty();
        line.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void LineParser_WithSlashesInsideASentence_KeepsThemInTheText()
    {
        LineModel line = ParseLine("Open https://example.com today.");

        line.Kind.ShouldBe(LineKindEnum.Sentence);
        line.Text.ShouldBe("Open https://example.com today.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void LineParser_WithAnEmptyLine_ReportsNothing(string text)
    {
        LineModel line = ParseLine(text);

        line.Kind.ShouldBe(LineKindEnum.Empty);
        line.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("a\nb\nc")]
    [InlineData("a\r\nb\r\nc")]
    [InlineData("a\rb\rc")]
    public void LineParser_WithAnyLineEnding_CountsLinesFromTheFirstLineOfTheBlock(string text)
    {
        IReadOnlyList<LineModel> lines = LineParser.Parse(new SourceBlockModel(text, FirstLine: 14));

        lines.Select(line => (line.Line, line.Text)).ShouldBe([(14, "a"), (15, "b"), (16, "c")]);
    }

    [Fact]
    public void LineParser_WithAColumnOffset_ShiftsEveryColumn()
    {
        LineModel line = LineParser.Parse(new SourceBlockModel("  WHEN x a..-b\nWHEN", 1, ColumnOffsets: [4, 0]))[0];

        line.Column.ShouldBe(7);
        line.Diagnostics.Select(diagnostic => diagnostic.Column).ShouldBe([7, 14]);
    }

    [Fact]
    public void LineParser_WithATab_ReportsAnError()
    {
        LineModel line = ParseLine("  \tCharge the card.");

        line.Diagnostics.ShouldBe(
            [new DiagnosticModel(DiagnosticCodes.TabIndentation, 1, 3, "Tab used for indentation")]);
        line.HasInvalidIndentation.ShouldBeTrue();
        line.Level.ShouldBe(2);
        line.Text.ShouldBe("Charge the card.");
    }

    [Theory]
    [InlineData(" x", 0)]
    [InlineData("   x", 1)]
    [InlineData("     x", 2)]
    public void LineParser_WithThreeSpaces_ReportsAnError(string text, int expectedLevel)
    {
        LineModel line = ParseLine(text);

        DiagnosticModel diagnostic = line.Diagnostics.ShouldHaveSingleItem();
        diagnostic.Code.ShouldBe(DiagnosticCodes.InvalidIndentation);
        diagnostic.Column.ShouldBe(1);
        line.Level.ShouldBe(expectedLevel);
        line.HasInvalidIndentation.ShouldBeTrue();
    }

    [Fact]
    public void LineParser_WithANonBreakingSpaceInTheIndentation_ReportsAnError()
    {
        LineModel line = ParseLine(" \u00A0Charge the card.");

        DiagnosticModel diagnostic = line.Diagnostics.ShouldHaveSingleItem();
        diagnostic.Code.ShouldBe(DiagnosticCodes.InvalidIndentation);
        diagnostic.Column.ShouldBe(2);
    }

    [Theory]
    [InlineData("x", 0)]
    [InlineData("  x", 1)]
    [InlineData("    x", 2)]
    public void LineParser_WithTwoSpacesPerLevel_SetsTheLevel(string text, int expectedLevel)
    {
        LineModel line = ParseLine(text);

        line.Level.ShouldBe(expectedLevel);
        line.HasInvalidIndentation.ShouldBeFalse();
        line.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void LineParser_WithAnUnknownUpperCaseFirstWord_ReportsUnknownKeyword()
    {
        LineModel line = ParseLine("  WHEN the goods arrive");

        line.Kind.ShouldBe(LineKindEnum.UnknownKeyword);
        line.Diagnostics.ShouldBe(
        [
            new DiagnosticModel(
                DiagnosticCodes.UnknownKeyword, 1, 3, "Unknown keyword 'WHEN', did you mean 'STARTS WHEN'?"),
        ]);
    }

    [Theory]
    [InlineData("WHEN", "STARTS WHEN")]
    [InlineData("ELSEIF x", "ELSE IF")]
    [InlineData("WHLIE x", "WHILE")]
    [InlineData("FOR x", "FOR EACH")]
    [InlineData("ON FAILURES", "ON FAILURE")]
    [InlineData("ON TIME", "ON TIMEOUT")]
    [InlineData("WAIT_UNTIL x", "WAIT UNTIL")]
    [InlineData("ELSE-IF x", "ELSE IF")]
    public void LineParser_WithAMisspelledKeyword_SuggestsTheClosestOne(string text, string expected)
    {
        ParseLine(text).Diagnostics.ShouldHaveSingleItem().Message.ShouldEndWith($"did you mean '{expected}'?");
    }

    [Theory]
    [InlineData("SMS is sent.", "SMS")]
    [InlineData("ČEKEJ na dopravce", "ČEKEJ")]
    public void LineParser_WithNothingSimilar_SuggestsNothing(string text, string word)
    {
        ParseLine(text).Diagnostics.ShouldHaveSingleItem().Message.ShouldBe($"Unknown keyword '{word}'");
    }

    [Fact]
    public void LineParser_WithALowerCaseKeyword_RecognisesTheKeyword()
    {
        LineModel line = ParseLine("if all items are in stock");

        line.Keyword.ShouldBe(KeywordEnum.If);
        line.Text.ShouldBe("all items are in stock");
        line.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void LineParser_WithAMixedCaseTwoWordKeyword_RecognisesTheKeyword()
    {
        ParseLine("Starts When the order comes.").Keyword.ShouldBe(KeywordEnum.StartsWhen);
    }

    [Fact]
    public void LineParser_WithASentenceStartingWithAKeywordWord_ReadsTheKeyword()
    {
        LineModel line = ParseLine("Finish packaging the box.");

        line.Keyword.ShouldBe(KeywordEnum.Finish);
        line.Text.ShouldBe("packaging the box.");
    }

    [Theory]
    [InlineData("FINISH.", nameof(KeywordEnum.Finish), "")]
    [InlineData("IF: all items are there", nameof(KeywordEnum.If), "all items are there")]
    [InlineData("IF (a or b)", nameof(KeywordEnum.If), "(a or b)")]
    public void LineParser_WithPunctuationAfterAKeyword_RecognisesTheKeyword(
        string text, string expected, string expectedText)
    {
        LineModel line = ParseLine(text);

        line.Keyword.ToString().ShouldBe(expected);
        line.Text.ShouldBe(expectedText);
    }

    [Theory]
    [InlineData("- Finish packaging the box.")]
    [InlineData("\"Finish\" packaging the box.")]
    [InlineData("– WHEN it is done, stop.")]
    public void LineParser_WithANonLetterFirst_ReadsASentence(string text)
    {
        LineModel line = ParseLine(text);

        line.Kind.ShouldBe(LineKindEnum.Sentence);
        line.Text.ShouldBe(text);
        line.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void LineParser_WithALeadingUnderscore_ReadsASentenceWithoutIt()
    {
        LineModel line = ParseLine("_Finish packaging the box. actor..jana");

        line.Kind.ShouldBe(LineKindEnum.Sentence);
        line.Text.ShouldBe("Finish packaging the box.");
        line.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("A pak zavolej skladu.")]
    [InlineData("Iffy orders go to Jana.")]
    [InlineData("Try-out versions are sent.")]
    [InlineData("API-based check runs.")]
    [InlineData("B2B customers get a discount.")]
    [InlineData("COVID-19 tests are packed.")]
    [InlineData("SMS's are sent.")]
    [InlineData("In the morning call the carrier.")]
    public void LineParser_WithASingleUpperCaseLetterFirst_TreatsItAsASentence(string text)
    {
        LineModel line = ParseLine(text);

        line.Kind.ShouldBe(LineKindEnum.Sentence);
        line.Text.ShouldBe(text);
        line.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("flow")]
    [InlineData("step")]
    [InlineData("actor")]
    [InlineData("input")]
    [InlineData("output")]
    [InlineData("Actor")]
    public void LineParser_WithAStandardTag_MarksItAsStandard(string key)
    {
        LineModel line = ParseLine($"Reserve the goods. {key}..sklad");

        line.Tags.ShouldHaveSingleItem().Kind.ShouldBe(TagKindEnum.Standard);
        line.Text.ShouldBe("Reserve the goods.");
    }

    [Fact]
    public void LineParser_WithACustomTag_MarksItAsCustomWithoutAnError()
    {
        LineModel line = ParseLine("Reserve the goods. priority..high");

        line.Tags.ShouldHaveSingleItem().Kind.ShouldBe(TagKindEnum.Custom);
        line.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void LineParser_WithADotAndHyphenInsideKeyAndValue_AcceptsTheTag()
    {
        LineModel line = ParseLine("Reserve. crm.ticket-id..order.items-2");

        TagModel tag = line.Tags.ShouldHaveSingleItem();
        tag.Key.ShouldBe("crm.ticket-id");
        tag.Value.ShouldBe("order.items-2");
        line.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Jana")]
    [InlineData("účetní")]
    [InlineData("u\u0301c\u030Cetni\u0301")]
    [InlineData("123")]
    [InlineData("हिन्दी")]
    public void LineParser_WithAnUpperCaseOrAccentedValue_AcceptsTheTag(string value)
    {
        LineModel line = ParseLine($"Pay. actor..{value}");

        line.Tags.ShouldHaveSingleItem();
        line.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void LineParser_WithAValueStartingWithAHyphen_ReportsAnError()
    {
        LineModel line = ParseLine("  Pay the invoice. actor..-jana");

        line.Diagnostics.ShouldBe(
        [
            new DiagnosticModel(
                DiagnosticCodes.InvalidTag, 1, 20, "Invalid tag 'actor..-jana': value starts with '-'"),
        ]);
        line.Tags.ShouldBeEmpty();
        line.Text.ShouldBe("Pay the invoice.");
    }

    [Theory]
    [InlineData("1actor..jana", "key starts with '1'")]
    [InlineData("-actor..jana", "key starts with '-'")]
    [InlineData("actor-..jana", "key ends with '-'")]
    [InlineData("crm--id..jana", "key contains '--'")]
    [InlineData("crm_id..jana", "key contains '_'")]
    [InlineData("actor..jana-", "value ends with '-'")]
    [InlineData("actor..jana.", "value ends with '.'")]
    [InlineData("actor..jana..novak", "value contains '..'")]
    [InlineData("actor..a-.b", "value contains '-.'")]
    [InlineData("actor..-", "value starts with '-'")]
    [InlineData("actor..jana😀x", "value contains '😀'")]
    public void LineParser_WithAMalformedTag_SaysWhatIsWrong(string tag, string reason)
    {
        ParseLine($"Pay. {tag}").Diagnostics.ShouldHaveSingleItem()
            .Message.ShouldBe($"Invalid tag '{tag}': {reason}");
    }

    [Theory]
    [InlineData("Wait for the carrier to come...")]
    [InlineData("He said \"later...\" and left.")]
    [InlineData("Then (maybe...) call.")]
    [InlineData("And ...nothing happens.")]
    [InlineData("So \"...nothing\" happens.")]
    [InlineData("A .. b")]
    public void LineParser_WithAnEllipsis_DoesNotTreatItAsATag(string text)
    {
        LineModel line = ParseLine($"- {text}");

        line.Tags.ShouldBeEmpty();
        line.Diagnostics.ShouldBeEmpty();
        line.Text.ShouldBe($"- {text}");
    }

    [Fact]
    public void LineParser_WithHalfOfASurrogatePairInATag_ReportsAnError()
    {
        // Built at run time, an attribute cannot hold text that is not valid Unicode.
        ParseLine($"Pay. actor..{(char)0xD800}x").Diagnostics.ShouldHaveSingleItem()
            .Message.ShouldEndWith("value starts with '\uFFFD'");
    }

    [Theory]
    [InlineData("- Compare https://github.com/a/b/compare/v1...v2 now.")]
    [InlineData("Open (https://example.com/a..b) now.")]
    public void LineParser_WithDotsInsideAWebAddress_DoesNotTreatItAsATag(string text)
    {
        LineModel line = ParseLine(text);

        line.Tags.ShouldBeEmpty();
        line.Diagnostics.ShouldBeEmpty();
        line.Text.ShouldBe(text);
    }

    [Fact]
    public void LineParser_WithATagBeforeAnUnknownKeyword_ReportsTheColumnOfTheWord()
    {
        ParseLine("actor..jana WHEN x").Diagnostics.ShouldHaveSingleItem().Column.ShouldBe(13);
    }

    [Fact]
    public void LineParser_WithARepeatedInputTag_KeepsBoth()
    {
        ParseLine("Pack. input..order input..address").Tags.Select(tag => tag.Value).ShouldBe(["order", "address"]);
    }

    [Fact]
    public void LineParser_WithATagBeforeTheKeyword_StillRecognisesTheKeyword()
    {
        LineModel line = ParseLine("actor..jana ELSE step..a IF late");

        line.Keyword.ShouldBe(KeywordEnum.ElseIf);
        line.Text.ShouldBe("late");
        line.Tags.Count.ShouldBe(2);
    }

    [Fact]
    public void LineParser_WithOnlyTags_ReadsASentenceWithoutText()
    {
        LineModel line = ParseLine("if..x");

        line.Kind.ShouldBe(LineKindEnum.Sentence);
        line.Text.ShouldBeEmpty();
        line.Tags.ShouldHaveSingleItem().Key.ShouldBe("if");
    }

    private static LineModel ParseLine(string text)
    {
        return LineParser.Parse(new SourceBlockModel(text, FirstLine: 1)).ShouldHaveSingleItem();
    }
}
