namespace FlowBizSpec.Definitions;

/// <summary>A definition cannot be stored, for example because the folder is read-only.</summary>
/// <param name="path">Path of the definition.</param>
/// <param name="innerException">The underlying failure.</param>
public sealed class DefinitionWriteException(string path, Exception innerException)
    : Exception($"Definition cannot be written: {path}", innerException)
{
    /// <summary>Path of the definition.</summary>
    public string Path { get; } = path;
}
