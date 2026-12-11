using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     A whole pile carried in the shop (#690). The player, with an empty hand, aims at a pile of 150 cards on the
///     storefront floor: the key hints name Shift with the right button, which puts the whole pile in the hand and
///     leaves none on the floor; the hints then name Q, which sets it down again whole in front of the player, where a
///     plain click takes its top card. With cards in hand, the right button, with or without Shift, aims a drop of them
///     and leaves the pile where it is.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPileCarrySceneTest
{
    private const int PileCount = 150;

    // A spot in the storefront with nothing within 2 m of it towards +X (ShopPutDownAtWallSceneTest), and the pile
    // that far towards +X from it.
    private const float OpenX = 5f;
    private const float OpenZ = 9f;
    private const float PileAhead = 1.6f;

    // How far a pile at rest may lie off the floor, and how far its up may lean from straight up.
    private const float FloorSlop = 0.02f;
    private const float Level = 0.99f;

    private static readonly ControlHint PickUpTheWholePile = new("Shift+RMB", "Pick up the whole pile");
    private static readonly ControlHint PutItDown = new("Q", "Put it down");

    private PutDownRig _rig = null!;
    private FastClock? _clock;

    [BeforeTest]
    public async Task Setup()
    {
        _clock = FastClock.Start();
        _rig = PutDownRig.Load();
        AddNode(_rig.Shop);
        await BoundedWait.SyncPhysicsFrames(2);
    }

    [AfterTest]
    public async Task Teardown()
    {
        _clock?.Dispose();
        await _rig.Unload();
        TestServices.Reset();
    }

    // E1 and E3: the hint names the move while the player aims at the pile; Shift and the right button then put the
    // whole pile in the hand as its only item, every card in it, no pile is left on the floor, and the hint names Q.
    [TestCase]
    public async Task E1_ShiftAndTheRightButtonPickUpTheWholePile()
    {
        var pile = await FaceAPile();
        await BoundedWait.Expect(() => _rig.Hints.Hints.Contains(PickUpTheWholePile),
            "the key hints naming Shift and the right button");

        _rig.PressRight(shift: true);
        _rig.ReleaseRight(shift: true);

        AssertThat(_rig.Hand.Items.ToArray()).IsEqual(new Node3D[] { pile });
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertBool(pile.IsHeld).IsTrue();
        AssertThat(LyingBundles()).IsEmpty();
        await BoundedWait.Expect(() => _rig.Hints.Hints.Contains(PutItDown) && !_rig.Hints.Hints
            .Contains(PickUpTheWholePile), "the key hints naming Q for the carried pile");
    }

    // E2: Q sets the carried pile down whole in front of the player: one pile of 150 cards on the floor, level, with
    // the same cards and seed, so the same top card shows, and an empty hand. A plain click then takes that top card.
    [TestCase]
    public async Task E2_QSetsTheCarriedPileDownWholeAndAPlainClickTakesItsTopCard()
    {
        var pile = await FaceAPile();
        var cards = pile.Cards.ToArray();
        var seed = pile.PileSeed;
        _rig.PressRight(shift: true);
        _rig.ReleaseRight(shift: true);
        AssertBool(pile.IsHeld).IsTrue();
        // Turned to the floor where the pile lay, empty now.
        _rig.Camera.LookAt(new Vector3(OpenX + PileAhead, 0f, OpenZ));
        var ahead = new Vector2(_rig.Ahead.X, _rig.Ahead.Z).Normalized();

        _rig.PressQ();

        await PutDownRig.ComeToRest(pile);
        AssertThat(_rig.Hand.Count).IsEqual(0);
        AssertThat(LyingBundles()).ContainsExactly(pile);
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertThat(pile.PileSeed).IsEqual(seed);
        AssertThat(pile.Cards.ToArray()).IsEqual(cards);
        AssertThat(pile.Peek()).IsEqual(cards[^1]);
        AssertLiesLevelOnTheFloorAhead(pile, ahead);

        _rig.Camera.LookAt(pile.GlobalPosition + Vector3.Up * 0.1f);
        await BoundedWait.Expect(() => _rig.Interaction.Target == pile, "the player aiming at the pile set down");
        _rig.Click();

        AssertThat(_rig.Hand.Items.OfType<CardController>().Select(card => card.LookSeed).ToArray())
            .IsEqual(new[] { cards[^1].LookSeed });
        AssertThat(pile.Count).IsEqual(PileCount - 1);
        AssertThat(pile.Peek()).IsEqual(cards[^2]);
    }

    // Keeps: with cards in hand, the right button aims a drop of them, with or without Shift, and the pile stays on
    // the floor with every card; no hint offers to pick it up. The drop is called off, so no card falls.
    [TestCase(true)]
    [TestCase(false)]
    public async Task WithCardsInHandTheRightButtonAimsADropAndLeavesThePile(bool shift)
    {
        var held = _rig.HoldCards(3);
        var pile = await FaceAPile();
        var parent = pile.GetParent();

        _rig.PressRight(shift);

        AssertBool(_rig.Dropper.IsPreparingDrop).IsTrue();
        AssertThat(_rig.Hand.Items.ToArray()).IsEqual(held.Cast<Node3D>().ToArray());
        AssertObject(pile.GetParent()).IsSame(parent);
        AssertBool(pile.IsHeld).IsFalse();
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertBool(_rig.Hints.Hints.Contains(PickUpTheWholePile)).IsFalse();

        _rig.Dropper.CancelDropPreparation();
        AssertThat(_rig.Hand.Count).IsEqual(held.Length);
    }

    private void AssertLiesLevelOnTheFloorAhead(CardBundle pile, Vector2 ahead)
    {
        AssertThat(pile.GlobalPosition.Y).IsBetween(-FloorSlop, FloorSlop);
        AssertThat(pile.GlobalBasis.Y.Dot(Vector3.Up)).IsGreater(Level);
        var offset = new Vector2(pile.GlobalPosition.X - _rig.Eye.X, pile.GlobalPosition.Z - _rig.Eye.Z);
        AssertThat(offset.Normalized().Dot(ahead)).IsGreater(0.9f);
    }

    // A pile of 150 cards on the storefront floor, and the player stood in front of it, aiming at it.
    private async Task<CardBundle> FaceAPile()
    {
        var pile = CardBundle.Create(CardBundleKind.Pile,
            Enumerable.Range(0, PileCount).Select(i => new StoredCard(null, 2000 + i, i + 1)));
        _rig.Shop.GetNode("World/Cards").AddChild(pile);
        pile.GlobalPosition = new Vector3(OpenX + PileAhead, 0f, OpenZ);
        await _rig.Stand(OpenX, OpenZ, _ => pile.GlobalPosition + Vector3.Up * 0.1f);
        await BoundedWait.Expect(() => _rig.Interaction.Target == pile, "the player aiming at the pile");
        return pile;
    }

    // The decks and piles lying in the shop: every one the hand does not carry.
    private CardBundle[] LyingBundles() =>
        _rig.Shop.GetTree().GetNodesInGroup(CardBundle.GroupName).OfType<CardBundle>()
            .Where(bundle => bundle.IsInsideTree() && !bundle.IsQueuedForDeletion() && !bundle.IsHeld).ToArray();
}
