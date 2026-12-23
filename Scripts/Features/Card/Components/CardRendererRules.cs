namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     What a <see cref="CardShaderRenderer" /> decides without touching the tree: when a bake can go ahead, what a
///     request answers while there is no material manager, and the names of the nodes it works with.
/// </summary>
public static class CardRendererRules
{
    /// <summary>The sibling that owns the card's material.</summary>
    public const string MaterialManagerNode = "MaterialManager";

    /// <summary>The baked mesh the material is applied to.</summary>
    public const string BoxNode = "OuterBox_Baked";

    /// <summary>The part that lights the material for the blacklight.</summary>
    public const string BlacklightNode = "BlacklightController";

    /// <summary>
    ///     The request number that names no request, so a map delivered for it is dropped. A renderer without a
    ///     material manager answers it.
    /// </summary>
    public const int NoRequest = 0;

    /// <summary>A card is baked once: the first template wins.</summary>
    public static bool ShouldBake(bool alreadyBaked) => !alreadyBaked;

    /// <summary>A deferred bake can apply only when both the mesh and the material manager are there.</summary>
    public static bool CanApplyBake(bool boxFound, bool hasMaterialManager) => boxFound && hasMaterialManager;

    /// <summary>Without a material manager no effects can show, so the flag reads false.</summary>
    public static bool ArtEffectsEnabled(bool? managerFlag) => managerFlag ?? false;
}
