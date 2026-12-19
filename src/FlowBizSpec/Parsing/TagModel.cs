using System.Text;

namespace FlowBizSpec.Parsing;

/// <summary>A valid tag. Two tags are equal when key and value match regardless of case.</summary>
/// <param name="Key">Text before the two dots.</param>
/// <param name="Value">Text after the two dots.</param>
/// <param name="Kind">Standard or custom.</param>
/// <param name="Column">Column the tag starts on, counted from one.</param>
internal sealed record TagModel(string Key, string Value, TagKindEnum Kind, int Column)
{
    /// <inheritdoc />
    public bool Equals(TagModel? other)
    {
        return other is not null
            && StringComparer.OrdinalIgnoreCase.Equals(Comparable(Key), Comparable(other.Key))
            && StringComparer.OrdinalIgnoreCase.Equals(Comparable(Value), Comparable(other.Value));
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return HashCode.Combine(
            StringComparer.OrdinalIgnoreCase.GetHashCode(Comparable(Key)),
            StringComparer.OrdinalIgnoreCase.GetHashCode(Comparable(Value)));
    }

    // The same accented letter may be stored as one character or as a letter and an accent.
    private static string Comparable(string text)
    {
        return text.Normalize(NormalizationForm.FormC);
    }
}
