using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Tests.Features.CardStacks.Models;

/// <summary>
///     A deck or pile as an item store: it gives its last card in first, keeps only cards, and takes nothing once its
///     last card is taken; plus what follows its count, its cards' seeds and when it may strap, join or gather.
/// </summary>
[TestSuite]
public class BundleRulesTest
{
    private static StoredCard Card(int look) => new(null, look, null);

    private static List<StoredCard> Cards(int count) => Enumerable.Range(1, count).Select(Card).ToList();

    [TestCase]
    public static void ATakeGivesTheLastCardsInInTheOrderTheyCame()
    {
        var cards = Cards(3);

        var taken = BundleRules.TakeLast(cards, 2);

        AssertThat(taken.Select(card => card.LookSeed).ToArray()).IsEqual(new int?[] { 2, 3 });
        AssertThat(cards.Select(card => card.LookSeed).ToArray()).IsEqual(new int?[] { 1 });
    }

    [TestCase]
    public static void ATakeOfMoreThanThereAreTakesThemAllAndANegativeOneNone()
    {
        var cards = Cards(2);

        AssertThat(BundleRules.TakeLast(cards, -1).Count).IsEqual(0);
        AssertThat(BundleRules.TakeLast(cards, 5).Count).IsEqual(2);
        AssertThat(cards.Count).IsEqual(0);
    }

    [TestCase]
    public static void TheTopCardIsTheLastInAndOnlyCardsGoIntoABundleThatStillHoldsSome()
    {
        var booster = new StoredContainer("res://Scenes/Shop/Items/Booster.tscn", CardContainerKind.Booster, 1, null);

        AssertThat(BundleRules.Top(Cards(3))).IsEqual(Card(3));
        AssertThat(BundleRules.Top([])).IsNull();
        AssertBool(BundleRules.Accepts(Card(9), 2)).IsTrue();
        AssertBool(BundleRules.Accepts(booster, 2)).IsFalse();
        AssertBool(BundleRules.Accepts(Card(9), 0)).IsFalse();
    }

    [TestCase]
    public static void ABundleKeepsTheSeedItIsGivenElseOneFromItsCards()
    {
        AssertThat(BundleRules.SeedOf(Cards(3), 42)).IsEqual(42);
        AssertThat(BundleRules.SeedOf(Cards(3), null)).IsEqual(PileLayout.SeedFor([1, 2, 3]));
    }

    [TestCase]
    public static void ACardWithoutASignatureIsMundane()
    {
        var signature = new CardSignature([0.5f, 0f, 0f, 0f, 0f, 0f, 0f, 0f]);

        AssertThat(BundleRules.SignatureOf(Card(1))).IsEqual(new CardSignature());
        AssertThat(BundleRules.SignatureOf(new StoredCard(signature, 1, null))).IsEqual(signature);
    }

    [TestCase]
    public static void APileJoinsTheCardsItTouchesOnlyWhileItLiesThere()
    {
        AssertBool(BundleRules.Joins(1, true, false)).IsTrue();
        AssertBool(BundleRules.Joins(0, true, false)).IsFalse();
        AssertBool(BundleRules.Joins(1, false, false)).IsFalse();
        AssertBool(BundleRules.Joins(1, true, true)).IsFalse();
    }

    [TestCase]
    public static void TheOutlineFollowsTheBoundsOfAPile()
    {
        var bounds = BundleRules.PileBounds(150);
        var outline = BundleRules.OutlineOf(bounds);

        AssertThat(bounds.X).IsEqual(2f * CardBundleRules.PileRadius(150));
        AssertThat(bounds.Y).IsEqual(CardBundleRules.PileHeight(150));
        AssertThat(outline.Size).IsEqual(bounds + Vector3.One * 0.04f);
        AssertThat(outline.Position).IsEqual(new Vector3(0f, bounds.Y / 2f, 0f));
    }

    [TestCase]
    public static void StrappingNeedsTwoCardsAndAFreeHand()
    {
        AssertBool(BundleRules.CanStrap(false, false, CardBundleRules.FewestToStrap)).IsTrue();
        AssertBool(BundleRules.CanStrap(false, false, 1)).IsFalse();
        AssertBool(BundleRules.CanStrap(true, false, 2)).IsFalse();
        AssertBool(BundleRules.CanStrap(false, true, 2)).IsFalse();
    }

    [TestCase]
    public static void ACardIsFreeOnACollisionLayerAndHeldByNoSlotOrHand()
    {
        AssertBool(BundleRules.IsFree(true, 2, false, false)).IsTrue();
        AssertBool(BundleRules.IsFree(false, 2, false, false)).IsFalse();
        AssertBool(BundleRules.IsFree(true, 0, false, false)).IsFalse();
        AssertBool(BundleRules.IsFree(true, 2, true, false)).IsFalse();
        AssertBool(BundleRules.IsFree(true, 2, false, true)).IsFalse();
    }
}
