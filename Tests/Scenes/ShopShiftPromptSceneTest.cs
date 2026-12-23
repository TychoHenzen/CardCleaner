using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Player.Ui;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The click prompt under the crosshair names the click that does what it says (#758): Shift+LMB on a target that
///     only a Shift-click takes from, LMB on one that a plain click works on. The HUD, the router and the interaction
///     ray all run for real in the shop.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopShiftPromptSceneTest : ShopShelfSceneTestBase
{
    private const string HudPath = "Player/AimHud/InteractionHud";
    private const int CardsInDeck = 5;

    // E1: 97 cards in hand leave room for 3 of the deck's 5, so a plain click does nothing and Shift+LMB takes 3.
    [TestCase]
    public async Task E1_ADeckTooBigForTheHandIsPromptedWithShiftLmb()
    {
        var held = Enumerable.Range(1, IHand.MostPlaces - 3).Select(NewCard).ToList();
        foreach (var card in held)
            AssertBool(_hand.TryTake(card)).IsTrue();
        var deck = MakeDeck();

        await AimAtDeck(deck);

        AssertBool(ReferenceEquals(_interaction.Target, deck))
            .OverrideFailureMessage($"aimed at {Describe(_interaction.Target)}, expected the deck").IsTrue();
        AssertThat(Hud.PromptKeyText).IsEqual("Shift+LMB");
        AssertThat(Hud.PromptText).IsEqual("Take 3 cards from the deck (5 in it)");

        _leftClick!.Invoke(new MouseActionArgs(true, false));
        AssertInt(deck.Count).IsEqual(CardsInDeck);

        _leftClick!.Invoke(new MouseActionArgs(true, true));
        AssertInt(_hand.Count).IsEqual(IHand.MostPlaces);
        AssertInt(deck.Count).IsEqual(2);
        await BoundedWait.ForQueuedFrees();
    }

    // E1: with an empty hand the free part of a stocked level takes only a Shift-click.
    [TestCase]
    public async Task E1_TheFreePartOfAStockedShelfLevelIsPromptedWithShiftLmb()
    {
        var target = TargetOf(_productShelf, "Slot1").Target;
        var level = target.Level!;
        var booster = new StoredContainer(BoosterScene, CardContainerKind.Booster, Seed, null);
        for (var i = 0; i < 3; i++)
            AssertBool(level.Put(booster with { Seed = Seed + (ulong)i })).IsTrue();
        await BoundedWait.SyncPhysicsFrames(1);

        await AimAt(level.Seats.First(seat => !seat.HasCards));
        await ShownByTheHud();

        AssertBool(ReferenceEquals(_interaction.Target, target))
            .OverrideFailureMessage($"aimed at {Describe(_interaction.Target)}, expected {target.Name}").IsTrue();
        AssertThat(Hud.PromptKeyText).IsEqual("Shift+LMB");
        AssertThat(Hud.PromptText).IsEqual("Take 3 booster packs from the shelf (3 in it)");
        await BoundedWait.ForQueuedFrees();
    }

    // Keeps: a plain click works on a deck that fits, so its prompt stays LMB.
    [TestCase]
    public async Task ADeckThatFitsTheHandIsStillPromptedWithLmb()
    {
        var deck = MakeDeck();

        await AimAtDeck(deck);

        AssertThat(Hud.PromptKeyText).IsEqual("LMB");
        AssertThat(Hud.PromptText).IsEqual("Unstrap the deck (5 cards)");
        await BoundedWait.ForQueuedFrees();
    }

    private InteractionHud Hud => _shop.GetNode<InteractionHud>(HudPath);

    // Held in the air well away from the shop's furniture, so nothing else is in the ray.
    private CardBundle MakeDeck()
    {
        var deck = CardBundle.Create(CardBundleKind.Deck,
            Enumerable.Range(0, CardsInDeck).Select(i => new StoredCard(null, i, i)));
        deck.Freeze = true;
        deck.Position = new Vector3(-30f, 1f, -20f);
        _shop.GetNode<Node3D>("World").AddChild(deck);
        return deck;
    }

    private async Task AimAtDeck(CardBundle deck)
    {
        // No floor lies out there, and a falling player would lose the aim.
        _player.SetPhysicsProcess(false);
        _player.GlobalPosition = new Vector3(deck.GlobalPosition.X, PlayerStandHeight,
            deck.GlobalPosition.Z - StandingDistance);
        _player.Rotation = Vector3.Zero;
        _interaction.Camera!.LookAt(deck.GlobalPosition);
        await BoundedWait.SyncPhysicsFrames(AimFrames);
        await ShownByTheHud();
    }

    // The HUD reads the scan in its _Process, which an awaited process frame resumes ahead of.
    private static async Task ShownByTheHud()
    {
        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;
    }
}
