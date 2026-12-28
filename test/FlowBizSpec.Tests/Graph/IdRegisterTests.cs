using FlowBizSpec.Diagnostics;
using FlowBizSpec.Graph;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Graph;

public sealed class IdRegisterTests
{
    private readonly List<DiagnosticModel> _diagnostics = [];

    [Fact]
    public void IdRegister_WithAnId_ReturnsItAsWritten()
    {
        new IdRegister(IdRegister.StepKey, _diagnostics).Register(Line("One. STEP..Payment")).ShouldBe("Payment");

        _diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void IdRegister_WithAccentsStoredApart_ReturnsThemJoined()
    {
        new IdRegister(IdRegister.StepKey, _diagnostics).Register(Line("One. step..u\u0301c\u030Cet")).ShouldBe("účet");
    }

    [Fact]
    public void IdRegister_WithTheSameIdReferredToTwice_AcceptsIt()
    {
        IdRegister register = new(IdRegister.FlowKey, _diagnostics);

        register.Refer(Line("RUN FLOW Refund flow..refund")).ShouldBe("refund");
        register.Refer(Line("RUN FLOW Refund flow..refund")).ShouldBe("refund");

        _diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void IdRegister_WithoutAnId_ReturnsTheSuggestedOne()
    {
        new IdRegister(IdRegister.StepKey, _diagnostics).Register(Line("Pack it.")).ShouldBe("pack-it");

        _diagnostics.ShouldHaveSingleItem().Code.ShouldBe(DiagnosticCodes.MissingStepId);
    }

    private static LineModel Line(string text)
    {
        return LineParser.Parse(new SourceBlockModel(text, 1)).ShouldHaveSingleItem();
    }
}
