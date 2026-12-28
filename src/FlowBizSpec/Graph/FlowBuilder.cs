using System.Diagnostics.CodeAnalysis;
using FlowBizSpec.Diagnostics;
using FlowBizSpec.Parsing;

namespace FlowBizSpec.Graph;

/// <summary>Builds the graph of one flow.</summary>
/// <param name="flowIds">Ids of all flows in the file.</param>
/// <param name="diagnostics">Receives the errors.</param>
/// <remarks>
/// The lines are read from top to bottom with a list of open arrows, the ways the flow can get to the next line.
/// A step takes them all and leaves one of its own. A condition only adds to them, <c>FINISH</c> drops them.
/// </remarks>
internal sealed class FlowBuilder(IdRegister flowIds, List<DiagnosticModel> diagnostics)
{
    private readonly List<ConditionModel> _conditions = [];

    private IdRegister _stepIds = new(IdRegister.StepKey, diagnostics);

    /// <summary>The nearest block the flow cannot end from, null outside of loops and branches.</summary>
    private string? _place;

    /// <summary>Builds the graph from the line with <c>FLOW</c> and its block.</summary>
    public FlowGraphModel Build(LineNode flow)
    {
        LineModel line = flow.Line!;
        LineModel[] lines = [.. LinesUnder(flow)];
        int errorsBefore = diagnostics.Count;
        diagnostics.AddRange(lines.Prepend(line).SelectMany(LineContentChecker.Check));

        string id = flowIds.Register(line);
        _stepIds = new IdRegister(IdRegister.StepKey, diagnostics, lines);
        List<StepModel> steps = [];
        AddBlock(flow, [new ArrowModel(ArrowModel.Start)], steps);
        if (steps.Count == 0 && diagnostics.Count == errorsBefore)
        {
            diagnostics.Add(
                new DiagnosticModel(DiagnosticCodes.MissingContent, line.Line, line.Column, "The flow has no steps"));
        }

        return new FlowGraphModel(id, _conditions, steps);
    }

    private static IEnumerable<LineModel> LinesUnder(LineNode node)
    {
        return node.Children.SelectMany(child => LinesUnder(child).Prepend(child.Line!));
    }

    private static List<ArrowModel> Require(IEnumerable<ArrowModel> arrows, params ConditionUseModel[] uses)
    {
        return [.. arrows.Select(arrow => arrow with { When = [.. arrow.When, .. uses] })];
    }

    /// <summary>Adds the steps of a block and returns the arrows that lead out of it.</summary>
    private List<ArrowModel> AddBlock(LineNode block, List<ArrowModel> arrows, List<StepModel> steps)
    {
        Queue<LineNode> nodes = new(block.Children);
        while (nodes.TryDequeue(out LineNode? node))
        {
            arrows = AddLine(node, nodes, ReportUnreachable(node.Line!, arrows), steps);
        }

        return arrows;
    }

    private List<ArrowModel> AddLine(
        LineNode node, Queue<LineNode> following, List<ArrowModel> arrows, List<StepModel> steps)
    {
        LineModel line = node.Line!;
        switch (line.Keyword)
        {
            case null when line.Text.Length == 0:
                // Only tags, which is reported already. An id suggested for them would lead the author astray.
                return arrows;

            case null:
                return AddStep(new StepModel(_stepIds.Register(line), line.Text, arrows), steps);

            case KeywordEnum.RunFlow:
                StepModel run = new(_stepIds.Register(line), line.Text, arrows) { RunsFlowId = flowIds.Refer(line) };
                return AddStep(run, steps);

            case KeywordEnum.If:
                return AddCondition(node, following, arrows, steps);

            case KeywordEnum.While or KeywordEnum.Repeat or KeywordEnum.ForEach:
                return AddLoop(node, following, arrows, steps);

            case KeywordEnum.InParallel:
                return [.. node.Children.SelectMany(branch => AddInside("a parallel branch", branch, arrows, steps))];

            case KeywordEnum.Finish:
                if (_place is not null)
                {
                    ReportNotSupported(line, $" inside {_place}");
                }

                return [];

            case KeywordEnum.Fail:
                ReportNotSupported(line);
                return [];

            case KeywordEnum.Flow:
                ReportNotSupported(line, " inside another flow");
                return arrows;

            case KeywordEnum.Try or KeywordEnum.Wait or KeywordEnum.WaitUntil:
                ReportNotSupported(line);
                return AddRestOfNotSupported(node, following, arrows, steps);

            default:
                // STARTS WHEN stays in the description only.
                return arrows;
        }
    }

    private static List<ArrowModel> AddStep(StepModel step, List<StepModel> steps)
    {
        steps.Add(step);
        return [new ArrowModel(step.Id)];
    }

    private List<ArrowModel> AddCondition(
        LineNode node, Queue<LineNode> following, List<ArrowModel> arrows, List<StepModel> steps)
    {
        List<ArrowModel> result = [];
        List<ArrowModel> remaining = arrows;
        LineNode? way = node;
        do
        {
            if (way.Line!.Keyword is KeywordEnum.Else)
            {
                result.AddRange(AddBlock(way, remaining, steps));
                return result;
            }

            string condition = AddConditionText(way.Line);
            result.AddRange(AddBlock(way, Require(remaining, new ConditionUseModel(condition, true)), steps));
            remaining = Require(remaining, new ConditionUseModel(condition, false));
        }
        while (TryTake(following, out way, KeywordEnum.ElseIf, KeywordEnum.Else));

        return [.. result, .. remaining];
    }

    private List<ArrowModel> AddLoop(
        LineNode node, Queue<LineNode> following, List<ArrowModel> arrows, List<StepModel> steps)
    {
        LineModel line = node.Line!;
        string id = _stepIds.Register(line);
        string? condition = line.Keyword is KeywordEnum.While ? AddConditionText(line) : null;
        List<StepModel> body = [];
        AddInside("a loop", node, [new ArrowModel(ArrowModel.Start)], body);

        LoopModel loop = line.Keyword switch
        {
            KeywordEnum.ForEach => new LoopModel(LoopKindEnum.ForEach, null, line.Text, body),
            KeywordEnum.While => new LoopModel(LoopKindEnum.While, condition, null, body),
            _ => new LoopModel(LoopKindEnum.Until, AddConditionText(following.Dequeue().Line!), null, body),
        };
        return AddStep(new StepModel(id, line.Text, arrows) { Loop = loop }, steps);
    }

    private List<ArrowModel> AddInside(
        string place, LineNode block, List<ArrowModel> arrows, List<StepModel> steps)
    {
        string? outer = _place;
        _place = place;
        List<ArrowModel> result = AddBlock(block, arrows, steps);
        _place = outer;
        return result;
    }

    /// <summary>Goes through the blocks of a construct that is not supported, so that their errors are reported too.</summary>
    private List<ArrowModel> AddRestOfNotSupported(
        LineNode node, Queue<LineNode> following, List<ArrowModel> arrows, List<StepModel> steps)
    {
        List<ArrowModel> result = AddBlock(node, arrows, steps);
        return TryTake(following, out LineNode? handler, KeywordEnum.OnFailure, KeywordEnum.OnTimeout)
            ? [.. result, .. AddBlock(handler, arrows, steps)]
            : result;
    }

    private static bool TryTake(
        Queue<LineNode> following, [NotNullWhen(true)] out LineNode? node, params KeywordEnum[] keywords)
    {
        node = null;
        return following.TryPeek(out LineNode? next)
            && next.Line!.Keyword is { } keyword
            && keywords.Contains(keyword)
            && following.TryDequeue(out node);
    }

    private string AddConditionText(LineModel line)
    {
        ConditionModel condition = new($"condition-{_conditions.Count + 1}", line.Text);
        _conditions.Add(condition);
        return condition.Id;
    }

    /// <summary>Reports a line no arrow leads to. The lines after it then follow as if there was one.</summary>
    private List<ArrowModel> ReportUnreachable(LineModel line, List<ArrowModel> arrows)
    {
        bool needsArrow = line.Keyword
            is not (KeywordEnum.Finish or KeywordEnum.Fail or KeywordEnum.StartsWhen or KeywordEnum.Flow);
        bool hasOnlyTags = line.Keyword is null && line.Text.Length == 0;
        if (arrows.Count > 0 || !needsArrow || hasOnlyTags)
        {
            return arrows;
        }

        string subject = line.Keyword is { } keyword
            ? $"'{Keywords.TextOf(keyword)}'"
            : $"Step '{IdRegister.FindStepId(line) ?? line.Text}'";
        diagnostics.Add(
            new DiagnosticModel(
                DiagnosticCodes.UnreachableStep,
                line.Line,
                line.Column,
                $"{subject} can never run, the flow ends before it"));
        return [new ArrowModel(ArrowModel.Start)];
    }

    private void ReportNotSupported(LineModel line, string place = "")
    {
        string keyword = Keywords.TextOf(line.Keyword!.Value);
        diagnostics.Add(
            new DiagnosticModel(
                DiagnosticCodes.NotSupportedYet,
                line.Line,
                line.Column,
                $"'{keyword}'{place} cannot be generated into a definition yet"));
    }
}
