namespace FlowBizSpec.Sources;

/// <summary>What a checked text contains.</summary>
public enum SourceKindEnum
{
    /// <summary>The whole text is one description.</summary>
    Flowbiz,

    /// <summary>Descriptions are the <c>flowbiz</c> code blocks of a Markdown document.</summary>
    Markdown,
}
