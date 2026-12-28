namespace FlowBizSpec.Graph;

/// <summary>What an arrow requires of one condition.</summary>
/// <param name="ConditionId">Id of the <see cref="ConditionModel"/>.</param>
/// <param name="Is">Whether the condition has to hold, or has to fail.</param>
internal sealed record ConditionUseModel(string ConditionId, bool Is);
