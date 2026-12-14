using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     A card pile of 150 cards behaves like a heavy physical object in the shop (#689): the player pushes it by
///     walking into it, a pile pushed off a table falls to the floor, and a carried pile is thrown with the left
///     button and lands. Through all of it the pile stays one pile of 150 cards that lies base down, and the key
///     hints name the throw while a pile is carried.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPilePhysicsSceneTest
{
    private const int PileCount = 150;

    // The storefront floor along z 7.5 has nothing on it for 12 m towards +X (the walls stand at x 0 and x 15.8), so
    // a player stood there looking along +X has the floor to themselves.
    private const float CorridorX = 2f;
    private const float CorridorZ = 7.5f;
    private const float EastWallX = 15.8f;

    // One second of game time: the physics steps of a 60 Hz engine (FastClock keeps every step 1/60 s).
    private const int OneSecond = 60;

    // The walking speed of the game settings, 5 m/s, and how far a pile must then move in that second.
    private const float LeastPush = 0.5f;

    // The player's capsule is 0.9 m from its middle to the floor; a table top lifts it by its own height.
    private const float PlayerStandHeight = 0.9f;
    private const float TableHeight = 0.8f;
    private static readonly Vector3 TableSize = new(2.4f, TableHeight, 1.6f);

    // How far a pile's rim may lie in a wall's face, which stands a few centimetres off the line the shop is laid on.
    private const float WallSlop = 0.1f;

    // How far a pile has dropped from the table top once it is falling.
    private const float FallenBy = 0.05f;

    // How far a pile at rest may lie off the floor, and how far its up may lean from straight up.
    private const float FloorSlop = 0.02f;
    private const float Level = 0.99f;

    private static readonly ControlHint ThrowThePile = new("LMB", "Throw the pile");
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
        Input.ActionRelease("ui_up");
        _clock?.Dispose();
        await _rig.Unload();
        TestServices.Reset();
    }

    // E1: the player stands 1 m from the middle of the pile, facing it, and walks at it for one second at the normal
    // walking speed. The pile has moved at least 0.5 m away, still 150 cards, still base down.
    [TestCase]
    public async Task E1_WalkingIntoAPileMovesItAlongTheFloor()
    {
        var pile = LayAPile(new Vector3(CorridorX + 1f, 0f, CorridorZ));
        await _rig.Stand(CorridorX, CorridorZ, _ => pile.GlobalPosition);
        await BoundedWait.SyncPhysicsFrames(OneSecond / 4);
        var start = pile.GlobalPosition;

        await Walk(OneSecond);

        AssertThat((pile.GlobalPosition - start).Dot(Vector3.Right)).IsGreaterEqual(LeastPush);
        AssertThat(LyingBundles()).ContainsExactly(pile);
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertLiesBaseDown(pile, 0f);
    }

    // E2: a pile on a table top 0.3 m from its edge, the player on the table top behind it. Walking into the pile
    // toward the edge pushes it off, and it comes to rest on the floor below the table as one pile of 150 cards.
    [TestCase]
    public async Task E2_APilePushedOffATableFallsToTheFloor()
    {
        var edge = CorridorX + 0.5f + TableSize.X;
        AssertThat(FurnitureIn(CorridorX + 0.5f, edge + 1.2f, TableSize.Z)).IsEmpty();
        var table = new StaticBody3D { Name = "Table", CollisionLayer = 1, CollisionMask = 0 };
        table.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = TableSize } });
        _rig.Shop.AddChild(table);
        table.GlobalPosition = new Vector3(edge - TableSize.X / 2f, TableHeight / 2f, CorridorZ);
        var pile = LayAPile(new Vector3(edge - 0.3f, TableHeight, CorridorZ));
        var standing = TableHeight + PlayerStandHeight;
        _rig.Player.GlobalPosition = new Vector3(pile.GlobalPosition.X - 1f, standing, CorridorZ);
        _rig.Player.Rotation = new Vector3(0f, -Mathf.Pi / 2f, 0f);
        await BoundedWait.SyncPhysicsFrames(OneSecond / 2);
        AssertThat(pile.GlobalPosition.Y).IsBetween(TableHeight - FloorSlop, TableHeight + FloorSlop);

        // Until the pile leaves the table top, and no longer, so the player does not follow it over the edge.
        Input.ActionPress("ui_up");
        var fell = await BoundedWait.SyncPhysicsFramesUntil(
            () => pile.GlobalPosition.Y < TableHeight - FallenBy, 5 * OneSecond);
        Input.ActionRelease("ui_up");
        AssertBool(fell).IsTrue();

        await PutDownRig.ComeToRest(pile);
        AssertThat(LyingBundles()).ContainsExactly(pile);
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertThat(pile.GlobalPosition.X).IsGreater(edge);
        AssertLiesBaseDown(pile, 0f);
    }

    // E3: the player carries a pile of 150 cards, stands in the open shop looking straight ahead and presses the left
    // button. The pile leaves the hand, flies, and rests on the floor at least 2 m in front of the player: one pile
    // of 150 cards, base down, with the same top card, and the hand is empty.
    [TestCase]
    public async Task E3_TheLeftButtonThrowsACarriedPile()
    {
        var pile = await CarryAPile();
        var cards = pile.Cards.ToArray();
        var from = _rig.Player.GlobalPosition;

        _rig.Click();

        AssertThat(_rig.Hand.Count).IsEqual(0);
        AssertBool(pile.IsHeld).IsFalse();
        await PutDownRig.ComeToRest(pile);
        AssertThat(_rig.Hand.Count).IsEqual(0);
        AssertThat(LyingBundles()).ContainsExactly(pile);
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertThat(pile.Cards.ToArray()).IsEqual(cards);
        AssertThat(pile.Peek()).IsEqual(cards[^1]);
        AssertThat((pile.GlobalPosition - from).Dot(Vector3.Right)).IsGreaterEqual(2f);
        AssertLiesBaseDown(pile, 0f);
    }

    // A throw aimed at a near wall is let go like any item: the pile starts in front of the wall and lies on this
    // side of it, whole.
    [TestCase]
    public async Task AThrowAtANearWallLeavesThePileInFrontOfIt()
    {
        var pile = await CarryAPile(EastWallX - 1.8f);

        _rig.Click();

        await PutDownRig.ComeToRest(pile);
        AssertThat(_rig.Hand.Count).IsEqual(0);
        AssertThat(LyingBundles()).ContainsExactly(pile);
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertThat(pile.GlobalPosition.X + CardBundleRules.PileRadius(PileCount)).IsLess(EastWallX + WallSlop);
        AssertLiesBaseDown(pile, 0f);
    }

    // E4: the hints of a carried pile name the left button throwing it, beside Q putting it down.
    [TestCase]
    public async Task E4_TheKeyHintsNameTheThrowWhileAPileIsCarried()
    {
        await CarryAPile();

        await BoundedWait.Expect(() => _rig.Hints.Hints.Contains(ThrowThePile) && _rig.Hints.Hints.Contains(PutItDown),
            "the key hints naming Q and the throw for the carried pile");
        var keys = _rig.Hints.Hints.ToList();
        AssertThat(keys.IndexOf(ThrowThePile)).IsEqual(keys.IndexOf(PutItDown) + 1);
    }

    // The pile lies on the floor (or a table top) at the given place, as a pile the cards formed would.
    private CardBundle LayAPile(Vector3 at)
    {
        var pile = CardBundle.Create(CardBundleKind.Pile,
            Enumerable.Range(0, PileCount).Select(i => new StoredCard(null, 2000 + i, i + 1)));
        _rig.Shop.GetNode("World/Cards").AddChild(pile);
        pile.GlobalPosition = at;
        return pile;
    }

    // The player stands at x, looking straight along +X, holding a pile they picked up whole from the floor ahead
    // with Shift and the right button.
    private async Task<CardBundle> CarryAPile(float x = CorridorX)
    {
        var pile = LayAPile(new Vector3(x + 1.6f, 0f, CorridorZ));
        await _rig.Stand(x, CorridorZ, _ => pile.GlobalPosition + Vector3.Up * 0.1f);
        await BoundedWait.Expect(() => _rig.Interaction.Target == pile, "the player aiming at the pile");
        _rig.PressRight(shift: true);
        _rig.ReleaseRight(shift: true);
        AssertBool(pile.IsHeld).IsTrue();
        _rig.Camera.LookAt(_rig.Eye + Vector3.Right);
        await BoundedWait.SyncPhysicsFrames(2);
        return pile;
    }

    // The player walks straight ahead (along +X) for that many physics steps.
    private async Task Walk(int steps)
    {
        _rig.Player.Rotation = new Vector3(0f, -Mathf.Pi / 2f, 0f);
        Input.ActionPress("ui_up");
        await BoundedWait.SyncPhysicsFrames(steps);
        Input.ActionRelease("ui_up");
    }

    private void AssertLiesBaseDown(CardBundle pile, float floor)
    {
        AssertThat(pile.GlobalPosition.Y).IsBetween(floor - FloorSlop, floor + FloorSlop);
        AssertThat(pile.GlobalBasis.Y.Dot(Vector3.Up)).IsGreater(Level);
    }

    // The decks and piles lying in the shop: every one the hand does not carry.
    private CardBundle[] LyingBundles() =>
        _rig.Shop.GetTree().GetNodesInGroup(CardBundle.GroupName).OfType<CardBundle>()
            .Where(bundle => bundle.IsInsideTree() && !bundle.IsQueuedForDeletion() && !bundle.IsHeld).ToArray();

    // What stands in the way over the floor between two x along the corridor, a box as deep as the table, up to 2 m.
    private Godot.Collections.Array<Godot.Collections.Dictionary> FurnitureIn(float fromX, float toX, float depth)
    {
        var box = new BoxShape3D { Size = new Vector3(toX - fromX, 2f, depth) };
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = box,
            Transform = new Transform3D(Basis.Identity, new Vector3((fromX + toX) / 2f, 1.05f, CorridorZ)),
            CollisionMask = 1
        };
        return _rig.Shop.GetWorld3D().DirectSpaceState.IntersectShape(query);
    }
}
