using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Resources;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Services;

[Tool]
[GlobalClass]
public partial class ResidualEnergyModifier : PinnedResource
{
    // Default values as constants
    private const string DefaultName = "";
    private const ModifierType DefaultType = ModifierType.Power;
    private const Element DefaultSourceElement = Element.Solidum;
    private const float DefaultIntensity = 1.0f;
    private const bool DefaultUsePositiveAspect = true;
    private const float DefaultBaseValue = 0f;
    private const string DefaultEffectTemplate = "";

    [Export] public string Name { get; set; } = DefaultName;
    [Export] public ModifierType Type { get; set; } = DefaultType;
    [Export] public Element SourceElement { get; set; } = DefaultSourceElement;
    [Export] public float Intensity { get; set; } = DefaultIntensity; // How strongly this element affects the modifier
    // Whether to use positive or negative aspect.
    [Export] public bool UsePositiveAspect { get; set; } = DefaultUsePositiveAspect;
    [Export] public float BaseValue { get; set; } = DefaultBaseValue; // Starting value before residual energy
    // Text template for describing the effect.
    [Export] public string EffectTemplate { get; set; } = DefaultEffectTemplate;

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(Name) => true,
            nameof(Type) => true,
            nameof(SourceElement) => true,
            nameof(Intensity) => true,
            nameof(UsePositiveAspect) => true,
            nameof(BaseValue) => true,
            nameof(EffectTemplate) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(Name) => DefaultName,
            nameof(Type) => (int)DefaultType,
            nameof(SourceElement) => (int)DefaultSourceElement,
            nameof(Intensity) => DefaultIntensity,
            nameof(UsePositiveAspect) => DefaultUsePositiveAspect,
            nameof(BaseValue) => DefaultBaseValue,
            nameof(EffectTemplate) => DefaultEffectTemplate,
            _ => base._PropertyGetRevert(property)
        };
    }

    public float CalculateEffect(Models.CardSignature residualEnergy)
    {
        return ResidualEnergyRules.Effect(residualEnergy[SourceElement], UsePositiveAspect, BaseValue, Intensity);
    }

    public string GenerateEffectText(Models.CardSignature residualEnergy)
    {
        return ResidualEnergyRules.Text(CalculateEffect(residualEnergy), Type, SourceElement, EffectTemplate);
    }

    public Aspect GetRelevantAspect()
    {
        return ResidualEnergyRules.AspectOf(SourceElement, UsePositiveAspect);
    }

    public static ResidualEnergyModifier CreatePowerModifier(Element element, bool positive = true,
        float intensity = 1.0f)
    {
        return From(ResidualEnergyRules.Power(element, positive, intensity));
    }

    public static ResidualEnergyModifier CreateCostModifier(Element element, bool positive = true,
        float intensity = 0.5f)
    {
        return From(ResidualEnergyRules.Cost(element, positive, intensity));
    }

    private static ResidualEnergyModifier From(ModifierRecipe recipe)
    {
        return new ResidualEnergyModifier
        {
            Name = recipe.Name,
            Type = recipe.Type,
            SourceElement = recipe.SourceElement,
            UsePositiveAspect = recipe.UsePositiveAspect,
            Intensity = recipe.Intensity,
            BaseValue = recipe.BaseValue,
            EffectTemplate = recipe.EffectTemplate
        };
    }
}
