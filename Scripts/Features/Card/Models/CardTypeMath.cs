using System;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Numerics;

namespace CardCleaner.Scripts.Features.Card.Models;

/// <summary>
///     What a <see cref="BaseCardType" /> decides about a signature, from plain values: whether it matches, how
///     heavily, which rarity the signature earns and what the card is worth. The type passes in its own settings and
///     the distances and residuals it measured.
/// </summary>
public static class CardTypeMath
{
    /// <summary>
    ///     Whether a signature <paramref name="distance" /> from the base matches: within
    ///     <paramref name="maxDistance" /> when that is above 0, else within the type's
    ///     <paramref name="matchRadius" />.
    /// </summary>
    public static bool CanMatch(float distance, float maxDistance, float matchRadius) =>
        distance <= (maxDistance > 0 ? maxDistance : matchRadius);

    /// <summary>
    ///     How strongly a signature <paramref name="distance" /> from the base matches: 0 outside
    ///     <paramref name="matchRadius" />, else the inverse distance, so closer signatures weigh more.
    /// </summary>
    public static float MatchWeight(float distance, float matchRadius)
    {
        if (distance > matchRadius) return 0f;

        return 1f / (1f + distance);
    }

    /// <summary>How far a residual deviates from the base, as 0 (none) to 1 (a total deviation of 4 or more).</summary>
    public static float Unusualness(CardSignature residual)
    {
        var totalDeviation = 0f;
        for (var i = 0; i < 8; i++)
            totalDeviation += CoreMath.Abs(residual[i]);

        return CoreMath.Clamp(totalDeviation / 4f, 0f, 1f);
    }

    /// <summary>
    ///     The rarity a signature earns: the base rarity raised by 0 to 2 levels by how unusual the residual (the
    ///     signature minus the base signature) is, never above legendary.
    /// </summary>
    public static CardRarity ActualRarity(CardRarity baseRarity, CardSignature residual)
    {
        var rarityBoost = CoreMath.FloorToInt(Unusualness(residual) * 2f);
        return (CardRarity)Math.Min((int)baseRarity + rarityBoost, (int)CardRarity.Legendary);
    }

    /// <summary>
    ///     The worth of a card of <paramref name="actualRarity" />: its base value times 1 (common) to 5 (legendary),
    ///     raised by half of <paramref name="powerModifier" />.
    /// </summary>
    public static float ActualValue(float baseValue, CardRarity actualRarity, float powerModifier)
    {
        var rarityMultiplier = (int)actualRarity + 1f;
        return baseValue * rarityMultiplier * (1f + powerModifier * 0.5f);
    }
}
