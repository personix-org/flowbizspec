using FlowBizSpec.Parsing;

namespace FlowBizSpec.Tests.Parsing;

public sealed class TagModelTests
{
    [Fact]
    public void TagModel_Equals_IgnoresCaseButNotDiacritics()
    {
        TagModel tag = Actor("Jana");

        tag.ShouldBe(Actor("jana"));
        tag.GetHashCode().ShouldBe(Actor("jana").GetHashCode());
        tag.ShouldNotBe(Actor("jána"));
    }

    [Fact]
    public void TagModel_Equals_IgnoresThePlaceAndTheUnicodeForm()
    {
        TagModel composed = new("actor", "jána", TagKindEnum.Standard, 1);
        TagModel decomposed = new("ACTOR", "ja\u0301na", TagKindEnum.Standard, 30);

        composed.ShouldBe(decomposed);
        composed.GetHashCode().ShouldBe(decomposed.GetHashCode());
    }

    [Fact]
    public void TagModel_Equals_DistinguishesTheKey()
    {
        Actor("jana").ShouldNotBe(new TagModel("input", "jana", TagKindEnum.Standard, 1));
        Actor("jana").Equals(null).ShouldBeFalse();
    }

    private static TagModel Actor(string value)
    {
        return new TagModel("actor", value, TagKindEnum.Standard, 1);
    }
}
