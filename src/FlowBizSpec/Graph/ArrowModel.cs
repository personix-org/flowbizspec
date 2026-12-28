namespace FlowBizSpec.Graph;

/// <summary>One way into a step.</summary>
/// <param name="From">Id of the step it leads from, or <see cref="Start"/>.</param>
/// <param name="When">What has to hold for the arrow to be taken, all of it. Empty when it is always taken.</param>
internal sealed record ArrowModel(string From, IReadOnlyList<ConditionUseModel> When)
{
    /// <summary>The place a flow or one pass of a loop begins. It cannot be the id of a step.</summary>
    public const string Start = "$start";

    /// <summary>Creates an arrow that is always taken.</summary>
    public ArrowModel(string from) : this(from, [])
    {
    }
}
