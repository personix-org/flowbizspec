using FlowBizSpec.Graph;

namespace FlowBizSpec.Tests.Graph;

public sealed class IdSuggesterTests
{
    [Theory]
    [InlineData("Charge the card.", "charge-the-card")]
    [InlineData("One two three four five six seven", "one-two-three-four-five-six")]
    [InlineData("Účetní vystaví fakturu č. 5", "účetní-vystaví-fakturu-č-5")]
    [InlineData("U\u0301c\u030Cetni\u0301", "účetní")]
    [InlineData("?!", "for-each")]
    [InlineData("", "for-each")]
    public void IdSuggester_JoinsTheWordsByHyphens(string text, string expected)
    {
        IdSuggester.Suggest(text, "FOR EACH", _ => false).ShouldBe(expected);
    }

    [Fact]
    public void IdSuggester_WithTakenIds_AddsTheFirstFreeNumber()
    {
        string[] taken = ["pack", "pack-2"];

        IdSuggester.Suggest("Pack", "step", taken.Contains).ShouldBe("pack-3");
    }
}
