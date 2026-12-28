using FlowBizSpec.Graph;
using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Graph;

/// <summary>Arrows are compared as text, for example <c>reservation → payment [condition-1]</c>.</summary>
public sealed class GraphBuilderTests
{
    [Fact]
    public void GraphBuilder_WithTwoSentences_ConnectsTheSecondToTheFirst()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW Order flow..order
              Reserve the goods. step..reservation
              Charge the card. step..payment
            """);

        graph.Id.ShouldBe("order");
        graph.Steps.Select(step => step.Name).ShouldBe(["Reserve the goods.", "Charge the card."]);
        Arrows(graph.Steps).ShouldBe(["$start → reservation", "reservation → payment"]);
    }

    [Fact]
    public void GraphBuilder_WithTheFirstSentence_ConnectsItToTheStart()
    {
        Arrows(BuildOne("FLOW a flow..a\n  One. step..one").Steps).ShouldBe(["$start → one"]);
    }

    [Fact]
    public void GraphBuilder_WithCommentsAndActors_LeavesThemOut()
    {
        FlowGraphModel graph = BuildOne(
            """
            // About the flow.
            FLOW Order flow..order actor..eshop
              STARTS WHEN the customer submits an order

              // Every item gets its own box.
              Reserve the goods. step..reservation actor..warehouse input..order output..box
            """);

        StepModel step = graph.Steps.ShouldHaveSingleItem();
        (step.Id, step.Name).ShouldBe(("reservation", "Reserve the goods."));
        (step.Loop, step.RunsFlowId).ShouldBe((null, null));
    }

    [Fact]
    public void GraphBuilder_WithIfAndElse_PutsOppositeConditionsOnTheArrows()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW Order flow..order
              Reserve the goods. step..reservation
              IF all items are in stock
                Charge the card. step..payment
              ELSE
                Tell the sales rep. step..notice
            """);

        graph.Conditions.ShouldBe([new ConditionModel("condition-1", "all items are in stock")]);
        Arrows(graph.Steps).ShouldBe(
        [
            "$start → reservation",
            "reservation → payment [condition-1]",
            "reservation → notice [not condition-1]",
        ]);
    }

    [Fact]
    public void GraphBuilder_WithElseIf_RequiresTheEarlierConditionsToFail()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              IF first
                One. step..one
              ELSE IF second
                Two. step..two
              ELSE
                Three. step..three
              Four. step..four
            """);

        graph.Conditions.Select(condition => condition.Text).ShouldBe(["first", "second"]);
        Arrows(graph.Steps).ShouldBe(
        [
            "$start → one [condition-1]",
            "$start → two [not condition-1, condition-2]",
            "$start → three [not condition-1, not condition-2]",
            "one → four",
            "two → four",
            "three → four",
        ]);
    }

    [Fact]
    public void GraphBuilder_WithAStepAfterIf_JoinsBothWays()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              IF first
                One. step..one
              ELSE
                Two. step..two
              Three. step..three
            """);

        Arrows([graph.Steps[^1]]).ShouldBe(["one → three", "two → three"]);
    }

    [Fact]
    public void GraphBuilder_WithIfWithoutElse_LeadsAnArrowAroundTheBlock()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              One. step..one
              IF first
                Two. step..two
              Three. step..three
            """);

        Arrows([graph.Steps[^1]]).ShouldBe(["two → three", "one → three [not condition-1]"]);
    }

    [Fact]
    public void GraphBuilder_WithNestedIf_KeepsTheOuterConditionOnItsOwnArrow()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              IF outer
                One. step..one
                IF inner
                  Two. step..two
            """);

        Arrows(graph.Steps).ShouldBe(["$start → one [condition-1]", "one → two [condition-2]"]);
    }

    [Fact]
    public void GraphBuilder_WithIfDirectlyInsideIf_RequiresBothAndLeadsTwoArrowsAround()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              One. step..one
              IF outer
                IF inner
                  Two. step..two
              Three. step..three
            """);

        Arrows([.. graph.Steps.Skip(1)]).ShouldBe(
        [
            "one → two [condition-1, condition-2]",
            "two → three",
            "one → three [condition-1, not condition-2]",
            "one → three [not condition-1]",
        ]);
    }

    [Fact]
    public void GraphBuilder_WithTwoConditionsInARow_TestsTheSecondOnEveryWayOutOfTheFirst()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              One. step..one
              IF first
                Two. step..two
              IF second
                Three. step..three
            """);

        Arrows([graph.Steps[^1]]).ShouldBe(
            ["two → three [condition-2]", "one → three [not condition-1, condition-2]"]);
    }

    [Fact]
    public void GraphBuilder_WithFinishInABranch_LeadsNoArrowOutOfIt()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              IF first
                One. step..one
                FINISH
              ELSE
                Two. step..two
              Three. step..three
            """);

        Arrows([graph.Steps[^1]]).ShouldBe(["two → three"]);
    }

    [Fact]
    public void GraphBuilder_WithALineMovedOutOfIf_ChangesTheGraph()
    {
        const string start = "FLOW a flow..a\n  IF first\n    One. step..one\n";

        IEnumerable<string> inside = Arrows(BuildOne(start + "    Two. step..two").Steps);
        IEnumerable<string> outside = Arrows(BuildOne(start + "  Two. step..two").Steps);

        inside.ShouldNotBe(outside);
    }

    [Fact]
    public void GraphBuilder_WithWhile_MakesOneStepWithItsOwnBody()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW Order flow..order
              WHILE some items are not packed step..packing
                Pick the item. step..pick
                Pack the item. step..pack
            """);

        StepModel loop = graph.Steps.ShouldHaveSingleItem();
        loop.Id.ShouldBe("packing");
        loop.Loop.ShouldNotBeNull();
        (loop.Loop.Kind, loop.Loop.ConditionId, loop.Loop.List).ShouldBe((LoopKindEnum.While, "condition-1", null));
        Arrows(loop.Loop.Steps).ShouldBe(["$start → pick", "pick → pack"]);
        graph.Conditions.ShouldBe([new ConditionModel("condition-1", "some items are not packed")]);
    }

    [Fact]
    public void GraphBuilder_WithRepeatUntil_ChecksTheConditionAfterThePass()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              REPEAT step..asking
                IF nobody answered
                  Ask. step..ask
              UNTIL the customer agrees
              Go on. step..on
            """);

        graph.Steps[0].Loop.ShouldNotBeNull();
        (graph.Steps[0].Loop!.Kind, graph.Steps[0].Loop!.ConditionId).ShouldBe((LoopKindEnum.Until, "condition-2"));
        graph.Conditions.Select(condition => condition.Text).ShouldBe(["nobody answered", "the customer agrees"]);
        Arrows([graph.Steps[1]]).ShouldBe(["asking → on"]);
    }

    [Fact]
    public void GraphBuilder_WithForEach_RepeatsOverTheList()
    {
        FlowGraphModel graph = BuildOne(
            "FLOW a flow..a\n  FOR EACH item IN the order step..reviews\n    Ask for a review. step..review");

        LoopModel loop = graph.Steps.ShouldHaveSingleItem().Loop.ShouldNotBeNull();
        (loop.Kind, loop.ConditionId, loop.List).ShouldBe((LoopKindEnum.ForEach, null, "item IN the order"));
        graph.Conditions.ShouldBeEmpty();
    }

    [Fact]
    public void GraphBuilder_WithALoopInsideALoop_NestsTheBodies()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              WHILE outer step..one
                FOR EACH item IN the box step..two
                  Pack. step..three
            """);

        StepModel inner = graph.Steps.ShouldHaveSingleItem().Loop!.Steps.ShouldHaveSingleItem();
        inner.Id.ShouldBe("two");
        inner.Loop!.Steps.ShouldHaveSingleItem().Id.ShouldBe("three");
    }

    [Fact]
    public void GraphBuilder_WithAStepAfterALoop_ConnectsItToTheLoop()
    {
        FlowGraphModel graph = BuildOne(
            "FLOW a flow..a\n  WHILE first step..loop\n    One. step..one\n  Two. step..two");

        Arrows(graph.Steps).ShouldBe(["$start → loop", "loop → two"]);
    }

    [Fact]
    public void GraphBuilder_WithBranches_StartsAllOfThemFromTheSameStep()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              Pay. step..payment
              IN PARALLEL
                BRANCH invoice
                  Issue the invoice. step..invoice
                BRANCH shipping
                  Book the carrier. step..shipping
            """);

        Arrows([.. graph.Steps.Skip(1)]).ShouldBe(["payment → invoice", "payment → shipping"]);
    }

    [Fact]
    public void GraphBuilder_WithAStepAfterBranches_WaitsForAllOfThem()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              IN PARALLEL
                BRANCH invoice
                  One. step..one
                  Two. step..two
                BRANCH shipping
                  Three. step..three
              Four. step..four
            """);

        Arrows([graph.Steps[^1]]).ShouldBe(["two → four", "three → four"]);
    }

    [Fact]
    public void GraphBuilder_WithNothingBeforeTheBranches_StartsThemFromTheStart()
    {
        FlowGraphModel graph = BuildOne(
            """
            FLOW a flow..a
              IN PARALLEL
                BRANCH invoice
                  One. step..one
                BRANCH shipping
                  Two. step..two
            """);

        Arrows(graph.Steps).ShouldBe(["$start → one", "$start → two"]);
    }

    [Fact]
    public void GraphBuilder_WithRunFlow_FillsInTheActionItself()
    {
        FlowGraphModel graph = BuildOne("FLOW a flow..a\n  RUN FLOW Refund flow..refund step..give-money-back");

        StepModel step = graph.Steps.ShouldHaveSingleItem();
        (step.Id, step.Name, step.RunsFlowId).ShouldBe(("give-money-back", "Refund", "refund"));
    }

    [Fact]
    public void GraphBuilder_WithTwoFlows_BuildsAGraphForEach()
    {
        GraphResultModel result = Build("FLOW a flow..a\n  One. step..one\nFLOW b flow..b\n  One. step..one");

        result.Diagnostics.ShouldBeEmpty();
        result.Graphs.Select(graph => graph.Id).ShouldBe(["a", "b"]);
    }

    [Fact]
    public void GraphBuilder_WithTheSameConditionTextTwice_KeepsTwoConditions()
    {
        FlowGraphModel graph = BuildOne(
            "FLOW a flow..a\n  IF x\n    One. step..one\n  IF x\n    Two. step..two");

        graph.Conditions.ShouldBe([new ConditionModel("condition-1", "x"), new ConditionModel("condition-2", "x")]);
    }

    [Fact]
    public void GraphBuilder_WithASentenceWithoutAStepTag_ReportsItAndSuggestsOne()
    {
        Errors("FLOW a flow..a\n  WHILE x step..packing\n    Pack the item.").ShouldBe(
            ["FBS0031 @3:5 Step has no id. Add a tag, for example 'step..pack-the-item'"]);
    }

    [Fact]
    public void GraphBuilder_WithALoopWithoutAStepTag_ReportsIt()
    {
        Errors("FLOW a flow..a\n  WHILE some are left\n    One. step..one").ShouldBe(
            ["FBS0031 @2:3 Step has no id. Add a tag, for example 'step..some-are-left'"]);
    }

    [Fact]
    public void GraphBuilder_WithRepeatWithoutAStepTag_SuggestsTheKeyword()
    {
        Errors("FLOW a flow..a\n  REPEAT\n    One. step..one\n  UNTIL x").ShouldBe(
            ["FBS0031 @2:3 Step has no id. Add a tag, for example 'step..repeat'"]);
    }

    [Fact]
    public void GraphBuilder_WithAFlowWithoutAFlowTag_ReportsIt()
    {
        Errors("FLOW Order fulfillment\n  One. step..one").ShouldBe(
            ["FBS0030 @1:1 Flow has no id. Add a tag, for example 'flow..order-fulfillment'"]);
    }

    [Fact]
    public void GraphBuilder_WithRunFlowWithoutAFlowTag_ReportsIt()
    {
        Errors("FLOW a flow..a\n  RUN FLOW Refund step..one").ShouldBe(
            ["FBS0030 @2:3 Flow has no id. Add a tag, for example 'flow..refund'"]);
    }

    [Fact]
    public void GraphBuilder_WithTheSameStepIdTwice_ReportsTheSecondOne()
    {
        Errors("FLOW a flow..a\n  One. step..one\n  WHILE x step..loop\n    Again. step..ONE").ShouldBe(
            ["FBS0032 @4:12 Step id 'ONE' is already used on line 2"]);
    }

    [Fact]
    public void GraphBuilder_WithTheSameFlowIdTwice_ReportsTheSecondOne()
    {
        Errors("FLOW a flow..a\n  One. step..one\nFLOW b flow..A\n  One. step..one").ShouldBe(
            ["FBS0032 @3:8 Flow id 'A' is already used on line 1"]);
    }

    [Fact]
    public void GraphBuilder_WithTwoIdsOnOneLine_ReportsTheSecondOne()
    {
        Errors("FLOW a flow..a\n  One. step..one step..two").ShouldBe(
            ["FBS0032 @2:18 Step has more than one id"]);
    }

    [Fact]
    public void GraphBuilder_WithASuggestionAlreadyTaken_SuggestsAnotherOne()
    {
        Errors("FLOW a flow..a\n  Pack it.\n  Pack it.\n  Done. step..pack-it").ShouldBe(
        [
            "FBS0031 @2:3 Step has no id. Add a tag, for example 'step..pack-it-2'",
            "FBS0031 @3:3 Step has no id. Add a tag, for example 'step..pack-it-3'",
        ]);
    }

    [Theory]
    [InlineData("Zavolej účetní, prosím!", "zavolej-účetní-prosím")]
    [InlineData("Ask the \"old\" customer's wife (again) for 2 more things today", "ask-the-old-customer-s-wife")]
    [InlineData("...", "step")]
    public void GraphBuilder_SuggestsAnIdThatIsAValidTag(string sentence, string expected)
    {
        Errors($"FLOW a flow..a\n  {sentence}").ShouldBe(
            [$"FBS0031 @2:3 Step has no id. Add a tag, for example 'step..{expected}'"]);
        Errors($"FLOW a flow..a\n  {sentence} step..{expected}").ShouldBeEmpty();
    }

    [Fact]
    public void GraphBuilder_WithTry_ReportsThatItIsNotSupportedYet()
    {
        Errors(
            """
            FLOW a flow..a
              TRY
                One. step..one
              ON FAILURE
                Two.
              Three. step..three
            """).ShouldBe(
        [
            "FBS0033 @2:3 'TRY' cannot be generated into a definition yet",
            "FBS0031 @5:5 Step has no id. Add a tag, for example 'step..two'",
        ]);
    }

    [Fact]
    public void GraphBuilder_WithWaiting_ReportsThatItIsNotSupportedYet()
    {
        Errors(
            """
            FLOW a flow..a
              WAIT UNTIL the carrier confirms AT MOST 2 days
              ON TIMEOUT
                One. step..one
              WAIT 2 days
              Two. step..two
            """).ShouldBe(
        [
            "FBS0033 @2:3 'WAIT UNTIL' cannot be generated into a definition yet",
            "FBS0033 @5:3 'WAIT' cannot be generated into a definition yet",
        ]);
    }

    [Fact]
    public void GraphBuilder_WithFail_ReportsThatItIsNotSupportedYet()
    {
        Errors("FLOW a flow..a\n  IF x\n    FAIL no money\n  One. step..one").ShouldBe(
            ["FBS0033 @3:5 'FAIL' cannot be generated into a definition yet"]);
    }

    [Theory]
    [InlineData("  WHILE x step..loop\n    IF y\n      FINISH\n    One. step..one", "a loop", 4)]
    [InlineData("  IN PARALLEL\n    BRANCH b\n      FINISH\n    BRANCH c\n      One. step..one", "a parallel branch", 4)]
    [InlineData("  IN PARALLEL\n    BRANCH b\n      REPEAT step..loop\n        FINISH\n      UNTIL z", "a loop", 5)]
    public void GraphBuilder_WithFinishInALoopOrABranch_ReportsThatItIsNotSupportedYet(
        string body, string place, int line)
    {
        Errors("FLOW a flow..a\n" + body).ShouldHaveSingleItem().ShouldMatch(
            $"^FBS0033 @{line}:\\d+ 'FINISH' inside {place} cannot be generated into a definition yet$");
    }

    [Fact]
    public void GraphBuilder_WithAFlowInsideAFlow_ReportsIt()
    {
        Errors("FLOW a flow..a\n  FLOW b flow..b\n    One. step..one").ShouldBe(
            ["FBS0033 @2:3 'FLOW' inside another flow cannot be generated into a definition yet"]);
    }

    [Fact]
    public void GraphBuilder_WithAStepAfterFinish_ReportsIt()
    {
        Errors("FLOW a flow..a\n  One. step..one\n  FINISH\n  Two. step..two").ShouldBe(
            ["FBS0034 @4:3 Step 'two' can never run, the flow ends before it"]);
    }

    [Fact]
    public void GraphBuilder_WithBothBranchesFinishing_ReportsTheNextStep()
    {
        Errors(
            """
            FLOW Order flow..order
              Reserve the goods. step..reservation
              IF all items are in stock
                Charge the card. step..payment
                FINISH
              ELSE
                FINISH
              Close the order. step..close
            """).ShouldBe(["FBS0034 @8:3 Step 'close' can never run, the flow ends before it"]);
    }

    [Fact]
    public void GraphBuilder_WithSeveralStepsAfterFinish_ReportsOnlyTheFirst()
    {
        Errors("FLOW a flow..a\n  FINISH\n  One. step..one\n  Two. step..two\n  Three. step..three").Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("IF x\n    One. step..one\n  ELSE\n    Two. step..two", "IF")]
    [InlineData("IN PARALLEL\n    BRANCH b\n      One. step..one\n    BRANCH c\n      Two. step..two", "IN PARALLEL")]
    public void GraphBuilder_WithABlockAfterFinish_ReportsTheBlockOnce(string block, string keyword)
    {
        Errors($"FLOW a flow..a\n  FINISH\n  {block}").ShouldBe(
            [$"FBS0034 @3:3 '{keyword}' can never run, the flow ends before it"]);
    }

    [Fact]
    public void GraphBuilder_WithFinishAtTheVeryEnd_ReturnsNoDiagnostics()
    {
        Errors(
            """
            FLOW a flow..a
              IF x
                FINISH
              ELSE
                One. step..one
                FINISH
              FINISH
            """).ShouldBeEmpty();
    }

    [Fact]
    public void GraphBuilder_WithLinesOutsideAnyFlow_ReportsTheFirst()
    {
        Errors("One. step..one\nTwo. step..two\nFLOW a flow..a\n  One. step..one").ShouldBe(
            ["FBS0030 @1:1 Nothing says which flow this belongs to. Start with FLOW and indent the line under it"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("// Nothing yet.")]
    public void GraphBuilder_WithoutAnyFlow_ReportsIt(string text)
    {
        Errors(text).ShouldBe(["FBS0030 @1:1 There is no FLOW to generate a definition from"]);
    }

    [Fact]
    public void GraphBuilder_WithALoopAfterAStep_StartsEachPassFromItsOwnBeginning()
    {
        FlowGraphModel graph = BuildOne(
            "FLOW a flow..a\n  One. step..one\n  WHILE x step..loop\n    Two. step..two\n  FINISH");

        Arrows(graph.Steps).ShouldBe(["$start → one", "one → loop"]);
        Arrows(graph.Steps[1].Loop!.Steps).ShouldBe(["$start → two"]);
    }

    [Fact]
    public void GraphBuilder_WithFinishAfterBranches_ReturnsNoDiagnostics()
    {
        Errors("FLOW a flow..a\n  IN PARALLEL\n    BRANCH b\n      One. step..one\n  FINISH").ShouldBeEmpty();
    }

    [Fact]
    public void GraphBuilder_WithRunFlowInAnotherCase_UsesTheIdOfTheDescribedFlow()
    {
        GraphResultModel result = Build(
            "FLOW a flow..a\n  RUN FLOW Refund flow..REFUND step..give\nFLOW Refund flow..refund\n  Pay. step..pay");

        result.Graphs[0].Steps[0].RunsFlowId.ShouldBe("refund");
    }

    [Fact]
    public void GraphBuilder_WithAFlowIdAlreadyTaken_SuggestsAnotherOne()
    {
        Errors("FLOW Refund\n  One. step..one\nFLOW b flow..refund\n  One. step..one").ShouldBe(
            ["FBS0030 @1:1 Flow has no id. Add a tag, for example 'flow..refund-2'"]);
    }

    [Fact]
    public void GraphBuilder_WithRunFlowWithoutAnIdOfADescribedFlow_SuggestsThatFlow()
    {
        Errors("FLOW a flow..a\n  RUN FLOW Refund step..one\nFLOW Refund flow..refund\n  One. step..one").ShouldBe(
            ["FBS0030 @2:3 Flow has no id. Add a tag, for example 'flow..refund'"]);
    }

    [Theory]
    [InlineData("  STARTS WHEN x")]
    [InlineData("  FINISH")]
    public void GraphBuilder_WithAFlowWithoutSteps_ReportsIt(string body)
    {
        Errors("FLOW a flow..a\n" + body).ShouldBe(["FBS0035 @1:1 The flow has no steps"]);
    }

    [Theory]
    [InlineData("FLOW a flow..a\n  IF\n    One. step..one", "FBS0035 @2:3 'IF' has no condition")]
    [InlineData(
        "FLOW a flow..a step..b\n  One. step..one",
        "FBS0036 @1:16 'step..b' would be lost, only a sentence, a loop and RUN FLOW have a step id")]
    [InlineData(
        "FLOW a flow..a\n  One. step..one\n  actor..jane",
        "FBS0035 @3:3 There are only tags, a step has to be described by a sentence")]
    public void GraphBuilder_WithAnIncompleteLine_ReportsItOnce(string text, string expected)
    {
        Errors(text).ShouldBe([expected]);
    }

    [Fact]
    public void GraphBuilder_WithOnlyTagsAfterFinish_ReportsTheStepAfterThem()
    {
        Errors("FLOW a flow..a\n  FINISH\n  actor..jane\n  Two. step..two").ShouldBe(
        [
            "FBS0035 @3:3 There are only tags, a step has to be described by a sentence",
            "FBS0034 @4:3 Step 'two' can never run, the flow ends before it",
        ]);
    }

    [Fact]
    public void GraphBuilder_WithAnError_ReturnsNoGraphs()
    {
        Build("FLOW a flow..a\n  One. step..one\nFLOW b\n  One. step..one").Graphs.ShouldBeEmpty();
    }

    private static GraphResultModel Build(string text)
    {
        return GraphBuilder.Build(LineParser.Parse(new SourceBlockModel(text, 1)));
    }

    private static FlowGraphModel BuildOne(string text)
    {
        GraphResultModel result = Build(text);
        result.Diagnostics.ShouldBeEmpty();
        return result.Graphs.ShouldHaveSingleItem();
    }

    private static List<string> Errors(string text)
    {
        return
        [
            .. Build(text).Diagnostics.Select(
                diagnostic => $"{diagnostic.Code} @{diagnostic.Line}:{diagnostic.Column} {diagnostic.Message}"),
        ];
    }

    private static List<string> Arrows(IEnumerable<StepModel> steps)
    {
        return
        [
            .. steps.SelectMany(step => step.PreviousSteps.Select(arrow => $"{arrow.From} → {step.Id}{When(arrow)}")),
        ];
    }

    private static string When(ArrowModel arrow)
    {
        IEnumerable<string> uses = arrow.When.Select(use => (use.Is ? string.Empty : "not ") + use.ConditionId);
        return arrow.When.Count == 0 ? string.Empty : $" [{string.Join(", ", uses)}]";
    }
}
