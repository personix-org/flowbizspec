using FlowBizSpec.Diagnostics;

namespace FlowBizSpec.Graph;

/// <summary>Result of turning a description into graphs.</summary>
/// <param name="Diagnostics">Why it cannot be turned into a graph.</param>
/// <param name="Graphs">One graph for each flow, none when there are errors.</param>
internal sealed record GraphResultModel(
    IReadOnlyList<DiagnosticModel> Diagnostics, IReadOnlyList<FlowGraphModel> Graphs);
