using System.Text;
using System.Text.Json.Nodes;
using FlowBizSpec.Definitions;
using FlowBizSpec.Graph;

namespace FlowBizSpec.Tests.Definitions;

public sealed class JsonDefinitionWriterTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("flowbiz-json-").FullName;

    private readonly JsonDefinitionWriter _writer = new();

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithASentence_LeavesTheActionEmpty()
    {
        string text = await WriteAsync(Graph("order", Step("reservation", "Ověř zboží & \"cenu\".")));

        text.ShouldBe(
            """
            {
              "id": "order",
              "conditions": [],
              "steps": [
                {
                  "id": "reservation",
                  "name": "Ověř zboží & \"cenu\".",
                  "previousSteps": [
                    {
                      "step": "$start"
                    }
                  ],
                  "action": null
                }
              ]
            }

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithConditions_WritesThemOnceAndRefersToThem()
    {
        FlowGraphModel graph = new(
            "order",
            [new ConditionModel("condition-1", "all items are in stock")],
            [
                new StepModel(
                    "payment",
                    "Pay.",
                    [new ArrowModel(ArrowModel.Start, [new ConditionUseModel("condition-1", true)])]),
                new StepModel(
                    "notice",
                    "Tell.",
                    [new ArrowModel(ArrowModel.Start, [new ConditionUseModel("condition-1", false)])]),
            ]);

        JsonNode definition = JsonNode.Parse(await WriteAsync(graph))!;

        ShouldBeJson(
            definition["conditions"],
            """[{ "id": "condition-1", "text": "all items are in stock", "expression": null }]""");
        ShouldBeJson(
            definition["steps"]![0]!["previousSteps"],
            """[{ "step": "$start", "when": [{ "condition": "condition-1", "is": true }] }]""");
        ShouldBeJson(
            definition["steps"]![1]!["previousSteps"],
            """[{ "step": "$start", "when": [{ "condition": "condition-1", "is": false }] }]""");
    }

    [Theory]
    [InlineData(LoopKindEnum.While, "while")]
    [InlineData(LoopKindEnum.Until, "until")]
    public async Task JsonDefinitionWriter_WithALoop_WritesNoArrowBack(object kind, string expected)
    {
        LoopModel loop = new((LoopKindEnum)kind, "condition-1", null, [Step("pick", "Pick.")]);

        JsonNode definition = JsonNode.Parse(
            await WriteAsync(Graph("order", Step("packing", "some are left") with { Loop = loop })))!;

        ShouldBeJson(
            definition["steps"],
            $$"""
            [{
              "id": "packing",
              "previousSteps": [{ "step": "$start" }],
              "repeat": { "kind": "{{expected}}", "condition": "condition-1" },
              "steps": [{
                "id": "pick", "name": "Pick.", "previousSteps": [{ "step": "$start" }], "action": null
              }]
            }]
            """);
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithALoopOverAList_WritesTheListInsteadOfACondition()
    {
        LoopModel loop = new(LoopKindEnum.ForEach, null, "item IN the order", [Step("review", "Ask.")]);

        JsonNode definition = JsonNode.Parse(
            await WriteAsync(Graph("order", Step("reviews", "item IN the order") with { Loop = loop })))!;

        ShouldBeJson(
            definition["steps"]![0]!["repeat"],
            """{ "kind": "forEach", "list": { "text": "item IN the order", "expression": null } }""");
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithAStepThatRunsAFlow_WritesTheAction()
    {
        JsonNode definition = JsonNode.Parse(
            await WriteAsync(Graph("order", Step("give-money-back", "Refund") with { RunsFlowId = "refund" })))!;

        ShouldBeJson(
            definition["steps"]![0]!["action"], """{ "kind": "flow", "parameters": { "flow": "refund" } }""");
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithTwoGraphs_ReturnsTheirPathsAndCreatesTheFolder()
    {
        string folder = Path.Combine(_directory, "new", "definitions");

        IReadOnlyList<string> files = await _writer.WriteAsync([Graph("order"), Graph("refund")], folder);

        files.ShouldBe([Path.Combine(folder, "order.json"), Path.Combine(folder, "refund.json")]);
        files.ShouldAllBe(file => File.Exists(file));
    }

    [Fact]
    public async Task JsonDefinitionWriter_WritesUtf8WithoutAByteOrderMark()
    {
        await _writer.WriteAsync([Graph("order")], _directory);

        (await File.ReadAllBytesAsync(Path.Combine(_directory, "order.json")))[0].ShouldBe((byte)'{');
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithAnExistingFile_ThrowsAndKeepsIt()
    {
        string path = Path.Combine(_directory, "order.json");
        await File.WriteAllTextAsync(path, "mine");

        DefinitionExistsException exception = await Should.ThrowAsync<DefinitionExistsException>(
            () => _writer.WriteAsync([Graph("order")], _directory));

        exception.Path.ShouldBe(path);
        exception.Message.ShouldBe($"{path} already exists and was not changed");
        (await File.ReadAllTextAsync(path)).ShouldBe("mine");
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithOneOfTwoFilesExisting_WritesNeither()
    {
        await File.WriteAllTextAsync(Path.Combine(_directory, "refund.json"), "mine");

        await Should.ThrowAsync<DefinitionExistsException>(
            () => _writer.WriteAsync([Graph("order"), Graph("refund")], _directory));

        Directory.GetFiles(_directory).ShouldHaveSingleItem().ShouldEndWith("refund.json");
    }

    [Fact]
    public async Task JsonDefinitionWriter_WithAFolderThatCannotBeCreated_SaysWhichDefinitionFailed()
    {
        string file = Path.Combine(_directory, "file");
        await File.WriteAllTextAsync(file, string.Empty);

        DefinitionWriteException exception = await Should.ThrowAsync<DefinitionWriteException>(
            () => _writer.WriteAsync([Graph("order")], file));

        exception.Path.ShouldBe(Path.Combine(file, "order.json"));
    }

    [Fact]
    public async Task JsonDefinitionWriter_WhenTheSecondFileFails_RemovesTheFirst()
    {
        // The name is over the limit of the file system, so the file cannot be created.
        string tooLong = new('a', 300);

        await Should.ThrowAsync<DefinitionWriteException>(
            () => _writer.WriteAsync([Graph("order"), Graph(tooLong)], _directory));

        Directory.GetFiles(_directory).ShouldBeEmpty();
    }

    [Fact]
    public async Task JsonDefinitionWriter_WhenCancelled_LeavesNothingBehind()
    {
        await Should.ThrowAsync<OperationCanceledException>(
            () => _writer.WriteAsync([Graph("order")], _directory, new CancellationToken(canceled: true)));

        Directory.GetFiles(_directory).ShouldBeEmpty();
    }

    private static FlowGraphModel Graph(string id, params StepModel[] steps)
    {
        return new FlowGraphModel(id, [], steps);
    }

    private static StepModel Step(string id, string name)
    {
        return new StepModel(id, name, [new ArrowModel(ArrowModel.Start)]);
    }

    private static void ShouldBeJson(JsonNode? actual, string expected)
    {
        actual.ShouldNotBeNull().ToJsonString().ShouldBe(JsonNode.Parse(expected)!.ToJsonString());
    }

    private async Task<string> WriteAsync(FlowGraphModel graph)
    {
        IReadOnlyList<string> files = await _writer.WriteAsync([graph], _directory);
        return await File.ReadAllTextAsync(files.ShouldHaveSingleItem(), Encoding.UTF8);
    }
}
