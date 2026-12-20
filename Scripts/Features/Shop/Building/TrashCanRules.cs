namespace CardCleaner.Scripts.Features.Shop.Building;

/// <summary>The fixed values of the trash can's interaction.</summary>
public static class TrashCanRules
{
    /// <summary>Metres from which the bin can be aimed at when it sets no range of its own.</summary>
    public const float DefaultInteractionRange = 4.5f;

    /// <summary>Layer 3, in the InteractionSystem mask.</summary>
    public const uint InteractableLayerBit = 4;
}
