namespace FlowBizSpec.Sources;

/// <summary>The source cannot be read, so there is nothing to check.</summary>
/// <param name="reason">Why, without the path.</param>
/// <param name="path">Path of the source.</param>
/// <param name="innerException">The underlying failure.</param>
public sealed class SourceReadException(string reason, string path, Exception? innerException = null)
    : Exception($"{reason}: {path}", innerException)
{
    /// <summary>Path of the source.</summary>
    public string Path { get; } = path;
}
