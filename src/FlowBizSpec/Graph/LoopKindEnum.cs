namespace FlowBizSpec.Graph;

/// <summary>What decides about the next pass of a loop.</summary>
internal enum LoopKindEnum
{
    /// <summary>A condition checked before each pass, the loop goes on while it holds.</summary>
    While,

    /// <summary>A condition checked after each pass, the loop goes on until it holds.</summary>
    Until,

    /// <summary>A list, one pass for each of its items.</summary>
    ForEach,
}
