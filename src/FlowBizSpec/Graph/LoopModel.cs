namespace FlowBizSpec.Graph;

/// <summary>The inside of a step that repeats.</summary>
/// <param name="Kind">What decides about the next pass.</param>
/// <param name="ConditionId">Id of the condition, null for <see cref="LoopKindEnum.ForEach"/>.</param>
/// <param name="List">What is gone through in the words of the description, null for the other kinds.</param>
/// <param name="Steps">Steps of one pass. Their arrows start at the beginning of the pass.</param>
internal sealed record LoopModel(
    LoopKindEnum Kind, string? ConditionId, string? List, IReadOnlyList<StepModel> Steps);
