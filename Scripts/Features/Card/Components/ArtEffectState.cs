using CardCleaner.Scripts.Features.Card.Models.Effects;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The latest art-effect request of a card's material, as its caller gave it, and the number of that request.
///     <see cref="CardMaterialManager" /> holds one, keeps the bevel map itself and writes <see cref="Effective" /> to
///     the shader. A bevel map is baked off the main thread, so it arrives for a request number and counts only while
///     that request is the latest one.
/// </summary>
public readonly record struct ArtEffectState(
    bool HasRequest, RarityEffect Rarity, ConditionEffect Condition, float Seed, bool HasMap, int Request)
{
    /// <summary>The state after a new request, which supersedes every earlier one and its pending map.</summary>
    public ArtEffectState Begin(RarityEffect rarity, ConditionEffect condition, float seed, bool hasMap) =>
        new(true, rarity, condition, seed, hasMap, Request + 1);

    /// <summary>
    ///     The state after the bevel map of <paramref name="request" /> arrives with the effect it was baked for, or
    ///     null when it must be dropped: before the first request there is no pending map, and a map for a superseded
    ///     request must not overwrite the effects of the newer one.
    /// </summary>
    public ArtEffectState? Deliver(int request, RarityEffect rarity)
    {
        if (Request == 0 || request != Request) return null;

        return this with { Rarity = rarity, HasMap = true };
    }

    /// <summary>
    ///     What the shader gets: the requested effects while they are <paramref name="enabled" />, none while they are
    ///     switched off. Null before the first request, when nothing is written.
    /// </summary>
    public ArtEffectValues? Effective(bool enabled)
    {
        if (!HasRequest) return null;

        return new ArtEffectValues(
            (int)(enabled ? Rarity : RarityEffect.None),
            (int)(enabled ? Condition : ConditionEffect.None),
            Seed,
            HasMap);
    }
}
