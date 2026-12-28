namespace FlowBizSpec.Definitions;

/// <summary>A definition is already there and may have actions and conditions filled in.</summary>
/// <param name="path">Path of the existing definition.</param>
public sealed class DefinitionExistsException(string path) : Exception($"{path} already exists and was not changed")
{
    /// <summary>Path of the existing definition.</summary>
    public string Path { get; } = path;
}
