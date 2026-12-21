using CardCleaner.Scripts.Core.Enumeration;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     The look of one card. <see cref="Look" /> is the look seed it was drawn with: none for a card with magical
///     potential, whose look comes from its signature. A picks array holds one chosen option index per layer, or null
///     for a layer with no option, in the order the catalog counts them: base, border, corners, banner, image
///     background, description box and energy container for the rarity, art, symbol and the two energy fills for the
///     base type.
/// </summary>
public sealed record CardLookPlan(
    CardRarity Rarity,
    bool Magical,
    int?[]? RarityPicks,
    int BaseType,
    int?[]? BasePicks,
    GemLook[] Gems,
    ArtEffectPlan ArtEffects,
    int? Look)
{
    /// <summary>The line printed on the banner.</summary>
    public string RarityName => Rarity.ToString();
}
