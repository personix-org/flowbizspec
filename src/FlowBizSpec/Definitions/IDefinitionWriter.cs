using FlowBizSpec.Graph;

namespace FlowBizSpec.Definitions;

/// <summary>Stores graphs as definitions a flow engine can load.</summary>
internal interface IDefinitionWriter
{
    /// <summary>Creates one definition for each graph, or none of them, and returns their paths.</summary>
    /// <exception cref="DefinitionExistsException">One of the definitions already exists.</exception>
    /// <exception cref="DefinitionWriteException">The definitions cannot be stored.</exception>
    Task<IReadOnlyList<string>> WriteAsync(
        IReadOnlyList<FlowGraphModel> graphs, string folder, CancellationToken cancellationToken = default);
}
