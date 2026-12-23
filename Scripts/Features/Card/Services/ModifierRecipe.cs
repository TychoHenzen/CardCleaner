using CardCleaner.Scripts.Core.Enumeration;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>The settings of one stock <see cref="ResidualEnergyModifier" />.</summary>
public sealed record ModifierRecipe(
    string Name,
    ModifierType Type,
    Element SourceElement,
    bool UsePositiveAspect,
    float Intensity,
    float BaseValue,
    string EffectTemplate);
