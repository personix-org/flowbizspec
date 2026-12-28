using FlowBizSpec.Diagnostics;

namespace FlowBizSpec;

/// <summary>Result of generating definitions from a description.</summary>
/// <param name="Diagnostics">Errors found in the description, sorted by line.</param>
/// <param name="Files">Paths of the created definitions, none when there are errors.</param>
public sealed record GenerationResultModel(IReadOnlyList<DiagnosticModel> Diagnostics, IReadOnlyList<string> Files);
