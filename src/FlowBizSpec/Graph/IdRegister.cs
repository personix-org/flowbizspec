using System.Text;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;

namespace FlowBizSpec.Graph;

/// <summary>Reads ids from the tags of one key and reports those that are missing or used twice.</summary>
/// <param name="key"><see cref="StepKey"/> or <see cref="FlowKey"/>.</param>
/// <param name="diagnostics">Receives the errors.</param>
/// <param name="lines">
/// All lines that name something by the key. Their ids are not suggested to another line, even when they come later.
/// </param>
internal sealed class IdRegister(string key, List<DiagnosticModel> diagnostics, IEnumerable<LineModel>? lines = null)
{
    /// <summary>Key of the tag with the id of a step.</summary>
    public const string StepKey = "step";

    /// <summary>Key of the tag with the id of a flow.</summary>
    public const string FlowKey = "flow";

    private readonly Dictionary<TagModel, int> _lineOfId = [];

    private readonly HashSet<TagModel> _taken =
        [.. (lines ?? []).SelectMany(line => line.Tags).Where(tag => IsOfKey(tag, key))];

    private string Subject => key == FlowKey ? "Flow" : "Step";

    /// <summary>Says whether the tag has the given key.</summary>
    public static bool IsOfKey(TagModel tag, string key)
    {
        return string.Equals(tag.Key, key, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Returns the id of the step the line describes, null when it has none.</summary>
    public static string? FindStepId(LineModel line)
    {
        return line.Tags.FirstOrDefault(tag => IsOfKey(tag, StepKey)) is { } tag ? ValueOf(tag) : null;
    }

    /// <summary>Returns the id of the line and remembers it. A missing one is replaced by the suggested one.</summary>
    public string Register(LineModel line)
    {
        TagModel? tag = Find(line);
        if (tag is null)
        {
            string suggestion = ReportMissing(line, id => _taken.Contains(TagOf(id)));
            _taken.Add(TagOf(suggestion));
            return suggestion;
        }

        if (!_lineOfId.TryAdd(tag, line.Line))
        {
            string problem = $"{Subject} id '{tag.Value}' is already used on line {_lineOfId[tag]}";
            diagnostics.Add(new DiagnosticModel(DiagnosticCodes.DuplicateId, line.Line, tag.Column, problem));
        }

        return ValueOf(tag);
    }

    /// <summary>
    /// Returns the id the line refers to, any number of lines may refer to the same one. Case does not matter in tags
    /// but it does in a definition, so an id from this file is returned the way it was named.
    /// </summary>
    public string Refer(LineModel line)
    {
        return Find(line) is { } tag
            ? ValueOf(_taken.TryGetValue(tag, out TagModel? named) ? named : tag)
            : ReportMissing(line, _ => false);
    }

    // The same accented letter may be stored in two ways, a definition always gets the same one.
    private static string ValueOf(TagModel tag)
    {
        return tag.Value.Normalize(NormalizationForm.FormC);
    }

    private TagModel? Find(LineModel line)
    {
        TagModel[] tags = [.. line.Tags.Where(tag => IsOfKey(tag, key))];
        if (tags.Length > 1)
        {
            diagnostics.Add(
                new DiagnosticModel(
                    DiagnosticCodes.DuplicateId, line.Line, tags[1].Column, $"{Subject} has more than one id"));
        }

        return tags.FirstOrDefault();
    }

    private string ReportMissing(LineModel line, Func<string, bool> isTaken)
    {
        string fallback = line.Keyword is { } keyword ? Keywords.TextOf(keyword) : key;
        string suggestion = IdSuggester.Suggest(line.Text, fallback, isTaken);
        diagnostics.Add(
            new DiagnosticModel(
                key == FlowKey ? DiagnosticCodes.MissingFlowId : DiagnosticCodes.MissingStepId,
                line.Line,
                line.Column,
                $"{Subject} has no id. Add a tag, for example '{key}..{suggestion}'"));
        return suggestion;
    }

    private TagModel TagOf(string id)
    {
        return new TagModel(key, id, TagKindEnum.Standard, Column: 0);
    }
}
