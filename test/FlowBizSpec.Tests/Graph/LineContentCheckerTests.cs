using FlowBizSpec.Diagnostics;
using FlowBizSpec.Graph;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Graph;

public sealed class LineContentCheckerTests
{
    [Theory]
    [InlineData("IF", "'IF' has no condition")]
    [InlineData("ELSE IF", "'ELSE IF' has no condition")]
    [InlineData("WHILE step..a", "'WHILE' has no condition")]
    [InlineData("UNTIL", "'UNTIL' has no condition")]
    [InlineData("FOR EACH step..a", "'FOR EACH' has no list")]
    [InlineData("RUN FLOW flow..a step..a", "'RUN FLOW' has no name")]
    [InlineData("actor..jane", "There are only tags, a step has to be described by a sentence")]
    public void LineContentChecker_WithoutText_ReportsIt(string line, string message)
    {
        DiagnosticModel diagnostic = Check(line).ShouldHaveSingleItem();

        (diagnostic.Code, diagnostic.Message).ShouldBe((DiagnosticCodes.MissingContent, message));
    }

    [Theory]
    [InlineData("IF x step..a", 6)]
    [InlineData("ELSE step..a", 6)]
    [InlineData("BRANCH b step..a", 10)]
    [InlineData("UNTIL x step..a", 9)]
    [InlineData("FINISH step..a", 8)]
    [InlineData("STARTS WHEN x step..a", 15)]
    [InlineData("FLOW x flow..a step..a", 16)]
    public void LineContentChecker_WithAStepIdWhereNoStepIs_ReportsIt(string line, int column)
    {
        DiagnosticModel diagnostic = Check(line).ShouldHaveSingleItem();

        (diagnostic.Code, diagnostic.Column).ShouldBe((DiagnosticCodes.LostContent, column));
        diagnostic.Message.ShouldBe("'step..a' would be lost, only a sentence, a loop and RUN FLOW have a step id");
    }

    [Fact]
    public void LineContentChecker_WithAFlowIdOnASentence_ReportsIt()
    {
        Check("Refund it. flow..refund step..a").ShouldHaveSingleItem().Message
            .ShouldBe("'flow..refund' would be lost, only FLOW and RUN FLOW have a flow id");
    }

    [Fact]
    public void LineContentChecker_WithTextAfterElse_SuggestsElseIf()
    {
        Check("ELSE the customer is foreign").ShouldHaveSingleItem().Message
            .ShouldBe("The text after 'ELSE' would be lost. Use 'ELSE IF' for another condition");
    }

    [Theory]
    [InlineData("Pay. step..a actor..jane")]
    [InlineData("REPEAT step..a")]
    [InlineData("ELSE")]
    [InlineData("WAIT UNTIL x step..a")]
    [InlineData("RUN FLOW b flow..b step..a")]
    public void LineContentChecker_WithACompleteLine_ReturnsNoDiagnostics(string line)
    {
        Check(line).ShouldBeEmpty();
    }

    private static IReadOnlyList<DiagnosticModel> Check(string line)
    {
        return [.. LineContentChecker.Check(LineParser.Parse(new SourceBlockModel(line, 1)).ShouldHaveSingleItem())];
    }
}
