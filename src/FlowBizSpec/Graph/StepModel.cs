namespace FlowBizSpec.Graph;

/// <summary>One step of a flow.</summary>
/// <param name="Id">Unique within the flow.</param>
/// <param name="Name">The step in the words of the description.</param>
/// <param name="PreviousSteps">
/// Arrows into the step. Two of them may lead from the same step under different conditions.
/// </param>
internal sealed record StepModel(string Id, string Name, IReadOnlyList<ArrowModel> PreviousSteps)
{
    /// <summary>What repeats inside the step, null when it is not a loop.</summary>
    public LoopModel? Loop { get; init; }

    /// <summary>Id of the flow the step runs, null when it does something else.</summary>
    public string? RunsFlowId { get; init; }
}
