using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Tests;

public class ElementRulesTests
{
    [Theory]
    [InlineData(Element.Lightning, Element.Fire, 1.5f)]
    [InlineData(Element.Fire, Element.Arcane, 1.5f)]
    [InlineData(Element.Arcane, Element.Lightning, 1.5f)]
    [InlineData(Element.Lightning, Element.Arcane, 0.5f)]
    [InlineData(Element.Arcane, Element.Fire, 0.5f)]
    [InlineData(Element.Fire, Element.Lightning, 0.5f)]
    [InlineData(Element.Arcane, Element.Arcane, 1.0f)]
    [InlineData(Element.Fire, Element.Fire, 1.0f)]
    [InlineData(Element.Lightning, Element.Lightning, 1.0f)]
    public void GetMultiplier_MatchesDesignTable(Element attacker, Element target, float expected)
    {
        Assert.Equal(expected, ElementRules.GetMultiplier(attacker, target));
    }

    [Fact]
    public void GetMultiplier_UnknownElement_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ElementRules.GetMultiplier((Element)99, Element.Fire));
    }
}
