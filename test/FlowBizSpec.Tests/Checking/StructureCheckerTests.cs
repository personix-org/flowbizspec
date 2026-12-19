using FlowBizSpec.Checking;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Checking;

public sealed class StructureCheckerTests
{
    [Fact]
    public void StructureChecker_WithIndentationJumpingTwoLevels_ReportsAnError()
    {
        ShouldReport(
            """
            IF a
                Too deep.
                Same depth, not reported again.
            """,
            (DiagnosticCodes.InvalidIndentation, 2, 5, "Indented by more than one level"));
    }

    [Fact]
    public void StructureChecker_WithAnIndentedFirstLine_ReportsAnError()
    {
        ShouldReport("  FINISH", (DiagnosticCodes.InvalidIndentation, 1, 3, "Indented by more than one level"));
    }

    [Fact]
    public void StructureChecker_WithElseWithoutIf_ReportsAnError()
    {
        ShouldReport(
            """
            A sentence.
            ELSE
              Something.
            """,
            (DiagnosticCodes.MissingCounterpart, 2, 1, "ELSE without a preceding IF"));
    }

    [Fact]
    public void StructureChecker_WithElseOnAnotherLevelThanIf_ReportsAnError()
    {
        ShouldReport(
            """
            WHILE x
              IF a
                Something.
            ELSE
              Something.
            """,
            (DiagnosticCodes.MissingCounterpart, 4, 1, "ELSE without a preceding IF"));
    }

    [Theory]
    [InlineData("ELSE IF b", "ELSE IF after ELSE")]
    [InlineData("ELSE", "ELSE after ELSE")]
    public void StructureChecker_WithElseIfAfterElse_ReportsAnError(string keyword, string message)
    {
        ShouldReport(
            $"""
             IF a
               Something.
             ELSE
               Something.
             {keyword}
               Something.
             """,
            (DiagnosticCodes.MissingCounterpart, 5, 1, message));
    }

    [Fact]
    public void StructureChecker_WithUntilWithoutRepeat_ReportsAnError()
    {
        ShouldReport("UNTIL done", (DiagnosticCodes.MissingCounterpart, 1, 1, "UNTIL without a preceding REPEAT"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\nFINISH")]
    public void StructureChecker_WithRepeatWithoutUntil_ReportsAnError(string rest)
    {
        ShouldReport(
            $"REPEAT\n  Something.{rest}",
            (DiagnosticCodes.MissingCounterpart, 1, 1, "REPEAT without UNTIL"));
    }

    [Fact]
    public void StructureChecker_WithOnTimeoutWithoutWaitUntil_ReportsAnError()
    {
        ShouldReport(
            "A sentence.\nON TIMEOUT\n  Something.",
            (DiagnosticCodes.MissingCounterpart, 2, 1, "ON TIMEOUT without a preceding WAIT UNTIL"));
    }

    [Fact]
    public void StructureChecker_WithOnFailureWithoutTry_ReportsAnError()
    {
        ShouldReport(
            "IF a\n  Something.\nON FAILURE\n  Something.",
            (DiagnosticCodes.MissingCounterpart, 3, 1, "ON FAILURE without a preceding TRY"));
    }

    [Fact]
    public void StructureChecker_WithBranchOutsideInParallel_ReportsAnError()
    {
        ShouldReport(
            "FLOW x\n  BRANCH a\n    Something.",
            (DiagnosticCodes.MissingCounterpart, 2, 3, "BRANCH outside IN PARALLEL"));
    }

    [Fact]
    public void StructureChecker_WithASentenceDirectlyUnderInParallel_ReportsAnError()
    {
        ShouldReport(
            "IN PARALLEL\n  Something.\n  BRANCH a\n    Something.",
            (DiagnosticCodes.MissingCounterpart, 2, 3, "Only BRANCH is allowed directly under IN PARALLEL"));
    }

    [Theory]
    [InlineData("FLOW x\n  IF a\n    STARTS WHEN b", 3, 5)]
    [InlineData("STARTS WHEN b", 1, 1)]
    public void StructureChecker_WithStartsWhenNotDirectlyUnderFlow_ReportsAnError(string text, int line, int column)
    {
        ShouldReport(
            text,
            (DiagnosticCodes.MissingCounterpart, line, column, "STARTS WHEN is allowed only directly under FLOW"));
    }

    [Fact]
    public void StructureChecker_WithACommentBetweenIfAndElse_AcceptsIt()
    {
        ShouldReport(
            """
            IF a
              Something.

                 // a comment at any indentation
            ELSE IF b
              Something.
            // another comment
            ELSE
              Something.
            """);
    }

    [Fact]
    public void StructureChecker_WithAllPairsComplete_AcceptsThem()
    {
        ShouldReport(
            """
            FLOW x
              STARTS WHEN a
              REPEAT
                Something.
              UNTIL done
              WAIT UNTIL b AT MOST 2 days
              ON TIMEOUT
                Something.
              TRY
                Something.
              ON FAILURE
                Something.
              IN PARALLEL
                BRANCH a
                  Something.
            """);
    }

    [Fact]
    public void StructureChecker_WithIfFollowedByALineAtTheSameLevel_ReportsAnEmptyBlock()
    {
        ShouldReport("IF a\nSomething.", (DiagnosticCodes.EmptyBlock, 1, 1, "Empty block after IF"));
    }

    [Fact]
    public void StructureChecker_WithABlockContainingOnlyAComment_ReportsAnEmptyBlock()
    {
        ShouldReport("TRY\n  // later\nFINISH", (DiagnosticCodes.EmptyBlock, 1, 1, "Empty block after TRY"));
    }

    [Fact]
    public void StructureChecker_WithAnEmptyBlockAtTheEndOfFile_ReportsIt()
    {
        ShouldReport(
            "TRY\n  Something.\nON FAILURE",
            (DiagnosticCodes.EmptyBlock, 3, 1, "Empty block after ON FAILURE"));
    }

    [Theory]
    [InlineData("FLOW x", "FLOW")]
    [InlineData("FOR EACH a IN b", "FOR EACH")]
    [InlineData("WHILE a", "WHILE")]
    [InlineData("IN PARALLEL", "IN PARALLEL")]
    public void StructureChecker_WithAnyOtherEmptyBlock_ReportsIt(string text, string keyword)
    {
        ShouldReport(text, (DiagnosticCodes.EmptyBlock, 1, 1, $"Empty block after {keyword}"));
    }

    [Fact]
    public void StructureChecker_WithFinishOrFailWithoutABlock_AcceptsIt()
    {
        ShouldReport("WAIT 2 days\nWAIT UNTIL x\nRUN FLOW y\nFINISH\nFAIL because");
    }

    [Fact]
    public void StructureChecker_WithALineIndentedUnderASentence_ReportsAnError()
    {
        ShouldReport(
            "Something.\n  Nested.\n  Nested too.",
            (DiagnosticCodes.InvalidIndentation, 2, 3, "A sentence cannot have a block"));
    }

    [Fact]
    public void StructureChecker_WithALineIndentedUnderAKeywordWithoutABlock_ReportsAnError()
    {
        ShouldReport("FINISH\n  Nested.", (DiagnosticCodes.InvalidIndentation, 2, 3, "FINISH cannot have a block"));
    }

    [Theory]
    [InlineData("IF a\n Something.\nELSE\n  Something.")]
    [InlineData("IF a\n\tSomething.\nELSE\n\tSomething.")]
    [InlineData("IF a\n   Something.\nELSE\n  Something.")]
    [InlineData(" IF a\n  Something.\nELSE\n  Something.")]
    [InlineData("REPEAT\n Something.\nUNTIL done")]
    [InlineData("FLOW a\n  IF x\n    A.\n ELSE\n    B.")]
    [InlineData("FLOW a\n IF x\n    A.\n  ELSE\n    B.")]
    [InlineData("FLOW a\n STARTS WHEN b\n  FINISH")]
    [InlineData("FLOW a\n  REPEAT\n    X.\n UNTIL done")]
    [InlineData("FLOW a\n  REPEAT\n    X.\n Wrong.\n  UNTIL done")]
    [InlineData("FLOW a\n  TRY\n    X.\n Wrong.\n  ON FAILURE\n    Y.")]
    [InlineData("IN PARALLEL\n  BRANCH a\n    X.\n   Y.")]
    [InlineData("IN PARALLEL\n BRANCH a\n    X.\n  BRANCH b\n    Y.")]
    [InlineData("FLOW a\n  IF x\n   WHILE y\n      Do it.")]
    public void StructureChecker_WithWrongIndentation_ReportsNoFollowingErrors(string text)
    {
        ShouldReport(text);
    }

    [Fact]
    public void StructureChecker_WithWrongIndentationElsewhere_StillReportsOtherErrors()
    {
        ShouldReport(
            "FLOW a\n  REPEAT\n    X.\n  Y.\n Wrong.",
            (DiagnosticCodes.MissingCounterpart, 2, 3, "REPEAT without UNTIL"));
        ShouldReport(
            "IF a\n  X.\nELSE\n  Y.\n Wrong.\nELSE\n  Z.",
            (DiagnosticCodes.MissingCounterpart, 6, 1, "ELSE after ELSE"));
    }

    [Fact]
    public void StructureChecker_WithIndentationJumpingThreeLevels_ReportsAnError()
    {
        ShouldReport(
            "IF a\n      Too deep.",
            (DiagnosticCodes.InvalidIndentation, 2, 7, "Indented by more than one level"));
    }

    [Theory]
    [InlineData("IFF a\n  Something.\nELSE\n  Something.")]
    [InlineData("REPEAT\n  Something.\nUNTILL done")]
    [InlineData("IN PARALLEL\n  BRNCH a\n    Something.")]
    [InlineData("PARALLEL\n  BRANCH a\n    Something.")]
    [InlineData("FLW a\n  STARTS WHEN b")]
    [InlineData("FLOW a\n  SMS is sent.\n    Something.")]
    public void StructureChecker_WithAnUnknownKeyword_ReportsNoFollowingErrors(string text)
    {
        ShouldReport(text);
    }

    [Fact]
    public void StructureChecker_WithBranchAtTheTopLevel_ReportsAnError()
    {
        ShouldReport(
            "BRANCH a\n  Something.",
            (DiagnosticCodes.MissingCounterpart, 1, 1, "BRANCH outside IN PARALLEL"));
    }

    private static void ShouldReport(
        string text, params (string Code, int Line, int Column, string Message)[] expected)
    {
        IReadOnlyList<LineModel> lines = LineParser.Parse(new SourceBlockModel(text, FirstLine: 1));
        lines.ShouldNotBeEmpty();

        StructureChecker.Check(lines)
            .Select(diagnostic => (diagnostic.Code, diagnostic.Line, diagnostic.Column, diagnostic.Message))
            .ShouldBe(expected);
    }
}
