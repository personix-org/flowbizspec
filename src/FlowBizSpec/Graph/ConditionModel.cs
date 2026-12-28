namespace FlowBizSpec.Graph;

/// <summary>A condition of a flow, written once and referred to from arrows and loops.</summary>
/// <param name="Id">Unique within the flow.</param>
/// <param name="Text">The condition in the words of the description.</param>
internal sealed record ConditionModel(string Id, string Text);
