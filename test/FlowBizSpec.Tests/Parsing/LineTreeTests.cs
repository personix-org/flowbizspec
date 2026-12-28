using FlowBizSpec.Parsing;
using FlowBizSpec.Sources;

namespace FlowBizSpec.Tests.Parsing;

public sealed class LineTreeTests
{
    [Fact]
    public void LineTree_NestsLinesByIndentation()
    {
        LineNode root = Build("FLOW a\n  IF x\n    One.\n  Two.\nFLOW b");

        root.Line.ShouldBeNull();
        root.Children.Select(node => node.Line!.Text).ShouldBe(["a", "b"]);
        root.Children[0].Children.Select(node => node.Line!.Text).ShouldBe(["x", "Two."]);
        root.Children[0].Children[0].Children.ShouldHaveSingleItem().Line!.Text.ShouldBe("One.");
    }

    [Fact]
    public void LineTree_WithCommentsAndEmptyLines_LeavesThemOut()
    {
        Build("// About\n\nFLOW a\n// Not indented\n  One.").Children
            .ShouldHaveSingleItem().Children.ShouldHaveSingleItem().Line!.Text.ShouldBe("One.");
    }

    private static LineNode Build(string text)
    {
        return LineTree.Build(LineParser.Parse(new SourceBlockModel(text, 1)));
    }
}
