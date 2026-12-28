namespace FlowBizSpec.Graph;

/// <summary>One flow as steps and arrows, regardless of how it is written down or stored.</summary>
/// <param name="Id">Id of the flow.</param>
/// <param name="Conditions">Every condition of the flow, those inside loops included.</param>
/// <param name="Steps">Steps in the order they are described. Those inside a loop belong to the loop.</param>
internal sealed record FlowGraphModel(
    string Id, IReadOnlyList<ConditionModel> Conditions, IReadOnlyList<StepModel> Steps);
