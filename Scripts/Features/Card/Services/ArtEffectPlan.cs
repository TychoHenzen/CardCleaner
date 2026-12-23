using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     The effects of a card's art. The rarity effects read the art's bevel map, which has to be baked first.
/// </summary>
public sealed record ArtEffectPlan(RarityEffect Rarity, ConditionEffect Condition)
{
    public bool NeedsBevelMap => Rarity != RarityEffect.None;

    /// <summary>
    ///     The rarity effect to show now, and the art whose bevel map has to be baked before
    ///     <see cref="Rarity" /> can show, if any. A card with no art has nothing to bake.
    /// </summary>
    public (RarityEffect Now, TArt? ArtToBake) Start<TArt>(TArt? art) where TArt : class
    {
        return NeedsBevelMap && art != null ? (RarityEffect.None, art) : (Rarity, null);
    }
}
