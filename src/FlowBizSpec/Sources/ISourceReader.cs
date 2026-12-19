namespace FlowBizSpec.Sources;

/// <summary>Loads the descriptions stored at a path.</summary>
public interface ISourceReader
{
    /// <summary>Reads every description at the path.</summary>
    /// <exception cref="SourceReadException">The source cannot be read.</exception>
    Task<IReadOnlyList<SourceBlockModel>> ReadAsync(string path, CancellationToken cancellationToken = default);
}
