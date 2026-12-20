using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Services;
using CardSignature = CardCleaner.Scripts.Features.Card.Models.CardSignature;
using ResidualEnergyModifier = CardCleaner.Scripts.Features.Card.Services.ResidualEnergyModifier;

namespace CardCleaner.Tests.Features.Card.Services;

/// <summary>
///     The resource only wires its exported settings into <see cref="ResidualEnergyRules" />, whose cases run in
///     <c>UnitTests</c>; this checks the wiring.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ResidualEnergyModifierTest
{
    [TestCase]
    public void TheEffectReadsTheSettingsAndTheCardsElement()
    {
        var modifier = new ResidualEnergyModifier
        {
            SourceElement = Element.Solidum,
            UsePositiveAspect = true,
            Intensity = 2.0f,
            BaseValue = 1.0f,
            EffectTemplate = "{TYPE} {ELEMENT} {VALUE}"
        };
        var signature = new CardSignature().With(Element.Solidum, 0.5f);

        Assertions.AssertFloat(modifier.CalculateEffect(signature)).IsEqual(2.0f);
        Assertions.AssertString(modifier.GenerateEffectText(signature))
            .IsEqual($"Power Solidum {2.0f.ToString("F1")}");
        Assertions.AssertThat(modifier.GetRelevantAspect()).IsEqual(Aspect.Tellus);
    }

    [TestCase]
    public void TheStockModifiersTakeTheirSettingsFromTheRecipes()
    {
        var power = ResidualEnergyModifier.CreatePowerModifier(Element.Febris, true, 1.5f);
        var cost = ResidualEnergyModifier.CreateCostModifier(Element.Febris);

        Assertions.AssertThat(power.Type).IsEqual(ModifierType.Power);
        Assertions.AssertFloat(power.Intensity).IsEqual(1.5f);
        Assertions.AssertString(power.Name).IsEqual(ResidualEnergyRules.Power(Element.Febris, true, 1.5f).Name);
        Assertions.AssertThat(cost.Type).IsEqual(ModifierType.Cost);
        Assertions.AssertFloat(cost.Intensity).IsEqual(-0.5f);
        Assertions.AssertFloat(cost.BaseValue).IsEqual(1.0f);
    }
}
