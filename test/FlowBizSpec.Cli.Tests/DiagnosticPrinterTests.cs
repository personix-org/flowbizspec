using FlowBizSpec.Diagnostics;

namespace FlowBizSpec.Cli.Tests;

public sealed class DiagnosticPrinterTests
{
    private readonly StringWriter _output = new() { NewLine = "\n" };

    [Fact]
    public void DiagnosticPrinter_PrintsFileLineColumnSeverityCodeAndMessage()
    {
        DiagnosticPrinter.Print([Tab(12)], "docs/order.flowbiz", _output);

        _output.ToString().ShouldBe("docs/order.flowbiz:12:1: error FBS0001: Tab used for indentation\n");
    }

    [Fact]
    public void DiagnosticPrinter_ForStandardInput_PrintsStdinAsTheFileName()
    {
        DiagnosticPrinter.Print([Tab(3)], DiagnosticPrinter.StandardInputName, _output);

        _output.ToString().ShouldStartWith("stdin:3:1: error");
    }

    [Fact]
    public void DiagnosticPrinter_WithSeveralDiagnostics_PrintsOneLineForEach()
    {
        DiagnosticPrinter.Print([Tab(1), Tab(2)], "a.md", _output);

        _output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(2);
    }

    private static DiagnosticModel Tab(int line)
    {
        return new DiagnosticModel(DiagnosticCodes.TabIndentation, line, 1, "Tab used for indentation");
    }
}
