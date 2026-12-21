using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Services;

namespace CardCleaner.Tests.Features.Card.Services;

[TestSuite]
public class ResidualEnergyRulesTest
{
    [TestCase]
    public static void APositiveElementAddsItsValueTimesTheIntensity()
    {
        var effect = ResidualEnergyRules.Effect(0.5f, true, 1.0f, 2.0f);

        Assertions.AssertFloat(effect).IsEqual(2.0f); // 1.0 + (0.5 * 2.0)
    }

    [TestCase]
    public static void ANegativeElementCountsWhenTheNegativeAspectIsWanted()
    {
        var effect = ResidualEnergyRules.Effect(-0.5f, false, 1.0f, 2.0f);

        Assertions.AssertFloat(effect).IsEqual(2.0f); // 1.0 + (0.5 * 2.0) after flipping
    }

    [TestCase]
    public static void TheWrongAspectGivesTheBaseValueOnly()
    {
        var effect = ResidualEnergyRules.Effect(-0.5f, true, 1.0f, 2.0f);

        Assertions.AssertFloat(effect).IsEqual(1.0f);
    }

    [TestCase]
    public static void AnElementAtZeroGivesTheBaseValue()
    {
        Assertions.AssertFloat(ResidualEnergyRules.Effect(0f, true, 1.5f, 2.0f)).IsEqual(1.5f);
        Assertions.AssertFloat(ResidualEnergyRules.Effect(0f, false, 1.5f, 2.0f)).IsEqual(1.5f);
    }

    [TestCase]
    public static void TheTextFillsTheTemplatePlaceholders()
    {
        var text = ResidualEnergyRules.Text(2.04f, ModifierType.Power, Element.Febris, "{TYPE} of {ELEMENT}: {VALUE}");

        Assertions.AssertString(text).IsEqual($"Power of Febris: {2.04f.ToString("F1")}");
    }

    [TestCase]
    public static void WithoutATemplateTheTextNamesTheTypeAndTheEffect()
    {
        Assertions.AssertString(ResidualEnergyRules.Text(1.26f, ModifierType.Cost, Element.Solidum, ""))
            .IsEqual($"Cost: {1.26f.ToString("F1")}");
    }

    [TestCase]
    public static void ThePowerModifierAddsTheElementAndStartsAtZero()
    {
        var recipe = ResidualEnergyRules.Power(Element.Febris, true, 1.5f);

        Assertions.AssertThat(recipe.Type).IsEqual(ModifierType.Power);
        Assertions.AssertThat(recipe.SourceElement).IsEqual(Element.Febris);
        Assertions.AssertBool(recipe.UsePositiveAspect).IsTrue();
        Assertions.AssertFloat(recipe.Intensity).IsEqual(1.5f);
        Assertions.AssertFloat(recipe.BaseValue).IsEqual(0.0f);
        Assertions.AssertString(recipe.EffectTemplate).IsEqual("Power +{VALUE}");
    }

    [TestCase]
    public static void TheCostModifierStartsAtOneAndFallsAsTheElementGrows()
    {
        var recipe = ResidualEnergyRules.Cost(Element.Febris, true, 0.5f);

        Assertions.AssertThat(recipe.Type).IsEqual(ModifierType.Cost);
        Assertions.AssertThat(recipe.SourceElement).IsEqual(Element.Febris);
        Assertions.AssertFloat(recipe.Intensity).IsEqual(-0.5f);
        Assertions.AssertFloat(recipe.BaseValue).IsEqual(1.0f);
        Assertions.AssertString(recipe.EffectTemplate).IsEqual("Cost {VALUE}");
    }

    [TestCase]
    public static void TheModifierNamesFollowTheAspect()
    {
        Assertions.AssertString(ResidualEnergyRules.Power(Element.Solidum, true, 1f).Name).IsEqual("Tellus Power");
        Assertions.AssertString(ResidualEnergyRules.Cost(Element.Solidum, false, 1f).Name)
            .IsEqual("Aeolis Efficiency");
    }

    [TestCase]
    public static void TheRelevantAspectFollowsTheSign()
    {
        Assertions.AssertThat(ResidualEnergyRules.AspectOf(Element.Solidum, true)).IsEqual(Aspect.Tellus);
        Assertions.AssertThat(ResidualEnergyRules.AspectOf(Element.Solidum, false)).IsEqual(Aspect.Aeolis);
    }
}
