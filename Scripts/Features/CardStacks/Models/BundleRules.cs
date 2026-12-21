using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>Where the highlight box round a bundle goes: its size and the height of its middle.</summary>
public readonly record struct BundleOutline(Vector3 Size, Vector3 Position);

/// <summary>
///     What a deck or pile does with its cards as an item store, and the shape that follows their count. The cards are
///     a list the bundle owns, first in first.
/// </summary>
public static class BundleRules
{
    /// <summary>The join area of a pile reaches this far past its dome, so a card resting on it overlaps it.</summary>
    public const float JoinMargin = 0.05f;

    private const float HighlightMargin = 0.04f;

    /// <summary>
    ///     The seed a bundle's cards are laid by: the one given, else one from the cards it starts with
    ///     (<see cref="PileLayout.SeedFor" />), fixed for the bundle's life and saved with it.
    /// </summary>
    public static int SeedOf(IEnumerable<StoredCard> cards, int? seed) =>
        seed ?? PileLayout.SeedFor(cards.Select(card => card.LookSeed).ToList());

    /// <summary>
    ///     Takes the last <paramref name="count" /> cards out of <paramref name="cards" /> (all of them at most), in
    ///     the order they came in.
    /// </summary>
    public static List<StoredCard> TakeLast(List<StoredCard> cards, int count)
    {
        var take = Math.Clamp(count, 0, cards.Count);
        var taken = cards.GetRange(cards.Count - take, take);
        cards.RemoveRange(cards.Count - take, take);
        return taken;
    }

    /// <summary>The card a take gives next, the last one in; null when there is none.</summary>
    public static StoredCard? Top(IReadOnlyList<StoredCard> cards) => cards.Count > 0 ? cards[^1] : null;

    /// <summary>A deck or pile keeps cards only, and an emptied one, already gone from the tree, takes nothing.</summary>
    public static bool Accepts(StoredItem item, int count) => item is StoredCard && count > 0;

    /// <summary>A card without a signature is a mundane card, as a body made from it would be.</summary>
    public static CardSignature SignatureOf(StoredCard card) => card.Signature ?? new CardSignature();

    /// <summary>Whether a pile takes in the loose cards that touch it now: it is there and nobody carries it.</summary>
    public static bool Joins(int cards, bool alive, bool held) => cards > 0 && alive && !held;

    /// <summary>The size a pile of <paramref name="count" /> cards fills.</summary>
    public static Vector3 PileBounds(int count)
    {
        var radius = CardBundleRules.PileRadius(count);
        return new Vector3(2f * radius, CardBundleRules.PileHeight(count), 2f * radius);
    }

    /// <summary>The highlight box round a bundle of this size standing on its base.</summary>
    public static BundleOutline OutlineOf(Vector3 bounds) =>
        new(bounds + Vector3.One * HighlightMargin, new Vector3(0f, bounds.Y / 2f, 0f));

    /// <summary>
    ///     The V key straps the hand into a deck: it needs <see cref="CardBundleRules.FewestToStrap" /> cards, and
    ///     neither a booster opening in the hand nor a drop being aimed.
    /// </summary>
    public static bool CanStrap(bool opening, bool aimingDrop, int cards) =>
        !opening && !aimingDrop && cards >= CardBundleRules.FewestToStrap;

    /// <summary>
    ///     Whether a card lies free in the world, so a pile may take it in: there, on a collision layer, and held by no
    ///     slot and no hand (whose cards hang under the camera).
    /// </summary>
    public static bool IsFree(bool alive, uint collisionLayer, bool inSlot, bool inHand) =>
        alive && collisionLayer != 0 && !inSlot && !inHand;
}
