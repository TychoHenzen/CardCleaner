namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     What the shader gets for the art-region effects: the effects that show (as their enum numbers), the seed, and
///     whether a bevel map is set.
/// </summary>
public readonly record struct ArtEffectValues(int Rarity, int Condition, float Seed, bool HasMap);
