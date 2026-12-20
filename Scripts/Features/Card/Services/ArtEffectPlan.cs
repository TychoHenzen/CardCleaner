using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>
///     The effects of a card's art. The rarity effects read the art's bevel map, which has to be baked first.
/// </summary>
public sealed record ArtEffectPlan(RarityEffect Rarity, ConditionEffect Condition)
{
    public bool NeedsBevelMap => Rarity != RarityEffect.None;
}
