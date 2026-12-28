using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;

namespace FlowBizSpec.Graph;

/// <summary>Turns the lines of a description into one graph for each flow.</summary>
/// <remarks>The syntax of the lines was already checked, so every keyword stands where it belongs.</remarks>
internal static class GraphBuilder
{
    /// <summary>Builds the graphs, or returns every reason why they cannot be built.</summary>
    public static GraphResultModel Build(IReadOnlyList<LineModel> lines)
    {
        LineNode root = LineTree.Build(lines);
        List<DiagnosticModel> diagnostics = [];
        List<FlowGraphModel> graphs = [];

        if (root.Children.FirstOrDefault(node => !IsFlow(node)) is { Line: { } outside })
        {
            diagnostics.Add(
                new DiagnosticModel(
                    DiagnosticCodes.MissingFlowId,
                    outside.Line,
                    outside.Column,
                    "Nothing says which flow this belongs to. Start with FLOW and indent the line under it"));
        }
        else if (root.Children.Count == 0)
        {
            diagnostics.Add(
                new DiagnosticModel(
                    DiagnosticCodes.MissingFlowId, 1, 1, "There is no FLOW to generate a definition from"));
        }

        LineNode[] flows = [.. root.Children.Where(IsFlow)];
        IdRegister flowIds = new(IdRegister.FlowKey, diagnostics, flows.Select(flow => flow.Line!));
        foreach (LineNode flow in flows)
        {
            graphs.Add(new FlowBuilder(flowIds, diagnostics).Build(flow));
        }

        return new GraphResultModel(diagnostics, diagnostics.Count == 0 ? graphs : []);
    }

    private static bool IsFlow(LineNode node)
    {
        return node.Line!.Keyword is KeywordEnum.Flow;
    }
}
