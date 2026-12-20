using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;

namespace CardCleaner.Scripts.Features.Card.Services;

/// <summary>What the look planner needs to know about the visuals a game has, as counts and weights.</summary>
public interface ICardLookCatalog
{
    int BaseTypeCount { get; }

    /// <summary>The seed a card with no look seed draws its picks from: a hash of its signature.</summary>
    ulong SignatureSeed(CardSignature signature);

    /// <summary>The random source the planner draws a card's picks from, seeded with <paramref name="seed" />.</summary>
    IRandom RandomFor(ulong seed);

    /// <summary>
    ///     The option count of each rarity layer, in <see cref="CardLookPlan.RarityPicks" /> order, or null when the
    ///     rarity has no visual.
    /// </summary>
    int[]? RarityOptionCounts(CardRarity rarity);

    /// <summary>The option count of each layer of base type <paramref name="index" />, in plan order.</summary>
    int[] BaseOptionCounts(int index);

    /// <summary>The chance weight of base type <paramref name="index" /> for the signature, or null if no match.</summary>
    float? BaseTypeMatchWeight(int index, CardSignature signature);
}
