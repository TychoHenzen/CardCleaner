using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Utilities;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     What a <see cref="ResidualEnergyModifier" /> works out from a card's residual energy: how strong its effect is,
///     the text that tells the player, which aspect it follows and the settings of the two stock modifiers. It takes
///     plain values, so a unit test needs no resource.
/// </summary>
public static class ResidualEnergyRules
{
    /// <summary>A power modifier gives no base value and adds the element's value times its intensity.</summary>
    public const float PowerBaseValue = 0f;

    /// <summary>A cost modifier starts at 1 and gets cheaper as the element grows.</summary>
    public const float CostBaseValue = 1f;

    public static float Effect(float elementValue, bool usePositiveAspect, float baseValue, float intensity)
    {
        // If we want the negative aspect, flip the value.
        var aligned = usePositiveAspect ? elementValue : -elementValue;

        // Only apply when the element is aligned with the desired aspect.
        return aligned < 0 ? baseValue : baseValue + aligned * intensity;
    }

    public static string Text(float effect, ModifierType type, Element source, string effectTemplate)
    {
        if (string.IsNullOrEmpty(effectTemplate))
            return $"{type}: {effect:F1}";

        return effectTemplate
            .Replace("{VALUE}", effect.ToString("F1"))
            .Replace("{TYPE}", type.ToString())
            .Replace("{ELEMENT}", source.ToString());
    }

    public static Aspect AspectOf(Element source, bool usePositiveAspect)
    {
        return usePositiveAspect ? source.Positive() : source.Negative();
    }

    public static ModifierRecipe Power(Element element, bool positive, float intensity)
    {
        return new ModifierRecipe(
            $"{AspectOf(element, positive)} Power", ModifierType.Power, element, positive, intensity,
            PowerBaseValue, "Power +{VALUE}");
    }

    public static ModifierRecipe Cost(Element element, bool positive, float intensity)
    {
        // The intensity is negative because more element means less cost.
        return new ModifierRecipe(
            $"{AspectOf(element, positive)} Efficiency", ModifierType.Cost, element, positive, -intensity,
            CostBaseValue, "Cost {VALUE}");
    }
}

/// <summary>The settings of one stock <see cref="ResidualEnergyModifier" />.</summary>
public sealed record ModifierRecipe(
    string Name,
    ModifierType Type,
    Element SourceElement,
    bool UsePositiveAspect,
    float Intensity,
    float BaseValue,
    string EffectTemplate);
