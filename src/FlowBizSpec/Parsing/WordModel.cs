namespace FlowBizSpec.Parsing;

/// <summary>A piece of a line between white space.</summary>
/// <param name="Text">The characters.</param>
/// <param name="Column">Column it starts on, counted from one.</param>
internal sealed record WordModel(string Text, int Column);
