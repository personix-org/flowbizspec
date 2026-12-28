using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using FlowBizSpec.Graph;

namespace FlowBizSpec.Definitions;

/// <summary>Writes each graph to a JSON file named after the flow.</summary>
/// <remarks>
/// Actions and the exact form of conditions cannot be told from a sentence. Their places are written as
/// <c>null</c> and filled in by hand, so an existing file is never overwritten.
/// </remarks>
internal sealed class JsonDefinitionWriter : IDefinitionWriter
{
    // The files are read by people, so letters with accents stay as they are.
    private static readonly JsonSerializerOptions Readable = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> WriteAsync(
        IReadOnlyList<FlowGraphModel> graphs, string folder, CancellationToken cancellationToken = default)
    {
        string[] paths = [.. graphs.Select(graph => Path.Combine(folder, $"{graph.Id}.json"))];
        if (paths.FirstOrDefault(Path.Exists) is { } existing)
        {
            throw new DefinitionExistsException(existing);
        }

        List<string> created = [];
        try
        {
            for (int index = 0; index < paths.Length; index++)
            {
                await WriteFileAsync(paths[index], ToJson(graphs[index]), created, cancellationToken);
            }
        }
        catch
        {
            created.ForEach(File.Delete);
            throw;
        }

        return paths;
    }

    private static async Task WriteFileAsync(
        string path, JsonObject definition, List<string> created, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        byte[] content = Utf8.GetBytes(definition.ToJsonString(Readable) + "\n");
        try
        {
            if (Path.GetDirectoryName(path) is { Length: > 0 } folder)
            {
                Directory.CreateDirectory(folder);
            }

            await using FileStream file = new(path, FileMode.CreateNew, FileAccess.Write);
            created.Add(path);
            await file.WriteAsync(content, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DefinitionWriteException(path, exception);
        }
    }

    private static JsonObject ToJson(FlowGraphModel graph)
    {
        return new JsonObject
        {
            ["id"] = graph.Id,
            ["conditions"] = ToArray(graph.Conditions, ToJson),
            ["steps"] = ToArray(graph.Steps, ToJson),
        };
    }

    private static JsonObject ToJson(ConditionModel condition)
    {
        return new JsonObject { ["id"] = condition.Id, ["text"] = condition.Text, ["expression"] = null };
    }

    private static JsonObject ToJson(StepModel step)
    {
        JsonArray previousSteps = ToArray(step.PreviousSteps, ToJson);
        if (step.Loop is { } loop)
        {
            return new JsonObject
            {
                ["id"] = step.Id,
                ["previousSteps"] = previousSteps,
                ["repeat"] = ToRepeat(loop),
                ["steps"] = ToArray(loop.Steps, ToJson),
            };
        }

        return new JsonObject
        {
            ["id"] = step.Id,
            ["name"] = step.Name,
            ["previousSteps"] = previousSteps,
            ["action"] = step.RunsFlowId is { } flow
                ? new JsonObject { ["kind"] = "flow", ["parameters"] = new JsonObject { ["flow"] = flow } }
                : null,
        };
    }

    private static JsonObject ToJson(ArrowModel arrow)
    {
        JsonObject json = new() { ["step"] = arrow.From };
        if (arrow.When.Count > 0)
        {
            json["when"] = ToArray(
                arrow.When, use => new JsonObject { ["condition"] = use.ConditionId, ["is"] = use.Is });
        }

        return json;
    }

    private static JsonObject ToRepeat(LoopModel loop)
    {
        return loop.Kind switch
        {
            LoopKindEnum.ForEach => new JsonObject
            {
                ["kind"] = "forEach",
                ["list"] = new JsonObject { ["text"] = loop.List, ["expression"] = null },
            },
            LoopKindEnum.Until => new JsonObject { ["kind"] = "until", ["condition"] = loop.ConditionId },
            _ => new JsonObject { ["kind"] = "while", ["condition"] = loop.ConditionId },
        };
    }

    private static JsonArray ToArray<T>(IEnumerable<T> items, Func<T, JsonObject> convert)
    {
        return new JsonArray([.. items.Select(convert)]);
    }
}
