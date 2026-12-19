namespace FlowBizSpec.Diagnostics;

/// <summary>One error found in a description.</summary>
/// <param name="Code">One of <see cref="DiagnosticCodes"/>.</param>
/// <param name="Line">Line in the source, counted from one.</param>
/// <param name="Column">Column on that line, counted from one.</param>
/// <param name="Message">What is wrong, in English.</param>
public sealed record DiagnosticModel(string Code, int Line, int Column, string Message);
