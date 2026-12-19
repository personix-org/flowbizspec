using FlowBizSpec.Diagnostics;

namespace FlowBizSpec.Cli;

/// <summary>Prints errors in the <c>file:line:column: error CODE: message</c> form editors can click through.</summary>
internal static class DiagnosticPrinter
{
    /// <summary>Name printed for text that came from standard input.</summary>
    public const string StandardInputName = "stdin";

    /// <summary>Prints one line for each error.</summary>
    public static void Print(IEnumerable<DiagnosticModel> diagnostics, string sourceName, TextWriter output)
    {
        foreach (DiagnosticModel diagnostic in diagnostics)
        {
            output.WriteLine(
                $"{sourceName}:{diagnostic.Line}:{diagnostic.Column}: error {diagnostic.Code}: {diagnostic.Message}");
        }
    }
}
