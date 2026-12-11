using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Whatever the player puts down, lets go of or straps into a deck in the shop lands on their own side of the wall
/// they face. The wall cases stand the player pressed against the storefront's left wall, the locked expansion lot
/// behind it. In open space each item still goes to its usual distance, and a drop onto a shelf or a pile still lands
/// on it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPutDownAtWallSceneTest
{
    // The storefront face of the left wall (x 0, 0.3 m thick), and the player's capsule radius away from it.
    private const float WallFace = 0.15f;
    private const float PressedAgainstWall = WallFace + 0.5f;
    private const float AlongWall = 9f;

    // A spot in the storefront with nothing within 2 m of it towards +X.
    private const float OpenX = 5f;
    private const float OpenZ = 9f;

    // How far a body at rest may sink into what it touches, and how far its lowest point may be off the floor.
    private const float ContactSlop = 0.01f;
    private const float FloorSlop = 0.02f;
    private const float Exact = 0.001f;

    private const float AboveSeat = 0.03f;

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

    [TestCase]
    public async Task E1_QAtTheWallLeavesTheBoosterPackOnTheStorefrontFloor()
    {
        var pack = _rig.Order("booster");
        var stood = await PressAgainstTheWall();
        AssertBool(_rig.Hand.TryTake(pack)).IsTrue();

        _rig.PressQ();

        await AssertComeToRestInFrontOfTheWall(stood, pack);
        AssertInt(_rig.Hand.Count).IsEqual(0);
    }

    [TestCase]
    public async Task E2_XAtTheWallLeavesTheCardOnTheStorefrontFloor()
    {
        var stood = await PressAgainstTheWall();
        _rig.HoldCards(3);
        var front = (RigidBody3D)_rig.Hand.Front!;

        _rig.PressX();

        await AssertComeToRestInFrontOfTheWall(stood, front);
        AssertInt(_rig.Hand.Count).IsEqual(2);
    }

    [TestCase]
    public async Task E3_AnAimedDropAtTheWallLeavesAllThreeCardsOnTheStorefrontFloor()
    {
        var stood = await PressAgainstTheWall();
        var cards = _rig.HoldCards(3);

        await AimAndDrop();

        await AssertComeToRestInFrontOfTheWall(stood, cards.Cast<RigidBody3D>().ToArray());
        AssertInt(_rig.Hand.Count).IsEqual(0);
    }

    [TestCase]
    public async Task E4_StrappingADeckAtTheWallLeavesItOnTheStorefrontFloor()
    {
        var stood = await PressAgainstTheWall();
        _rig.HoldCards(3);

        _rig.PressV();

        var deck = _rig.Deck();
        AssertThat(deck.Count).IsEqual(3);
        await AssertComeToRestInFrontOfTheWall(stood, deck);

        // The deck passed through the player on its way down; once the player steps away from it, they collide again.
        await _rig.Stand(OpenX, OpenZ, eye => eye + Vector3.Right);
        AssertInt(deck.GetCollisionExceptions().Count).IsEqual(0);
        AssertInt(_rig.Player.GetCollisionExceptions().Count).IsEqual(0);
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task InOpenSpaceEachItemGoesToItsUsualDistance()
    {
        var pack = _rig.Order("booster");
        await _rig.Stand(OpenX, OpenZ, eye => eye + Vector3.Right);
        AssertBool(_rig.Hand.TryTake(pack)).IsTrue();

        var ahead = _rig.Eye + _rig.Ahead * 1.5f;
        _rig.PressQ();
        AssertAt(pack, ahead, "Q");

        var single = _rig.HoldCards(1)[0];
        var hung = single.GlobalPosition;
        _rig.PressX();
        AssertAt(single, hung, "X");

        await AssertAnAimedDropLaysCardsOneMetreAhead();

        _rig.HoldCards(2);
        var strapped = _rig.Eye + _rig.Ahead * 1.2f;
        _rig.PressV();
        AssertAt(_rig.Deck(), strapped, "V");
        AssertInt(_rig.Player.GetCollisionExceptions().Count).IsEqual(0);
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task ADeckStrappedFacingAShelfStopsInFrontOfIt()
    {
        var shelf = _rig.Shop.GetNode<Node3D>("World/Furniture/ProductShelf");
        var face = PutDownRig.Bounds(shelf).End.X;
        await _rig.Stand(face + 1f, shelf.GlobalPosition.Z, eye => eye + Vector3.Left);
        _rig.HoldCards(3);
        AssertBool(_rig.Eye.X - 1.2f < face).OverrideFailureMessage($"the shelf at x {face} is out of reach").IsTrue();

        _rig.PressV();

        var nearest = PutDownRig.Bounds(_rig.Deck()).Position.X;
        AssertBool(nearest > face).OverrideFailureMessage($"deck reaches x {nearest}, shelf face {face}").IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task ALooseItemAheadDoesNotShortenTheDistance()
    {
        var box = _rig.Order("cardboard_box");
        var pack = _rig.Order("booster");
        await _rig.Stand(OpenX, OpenZ, eye => eye + Vector3.Right);
        box.Freeze = true;
        box.GlobalTransform = new Transform3D(Basis.Identity,
            _rig.Eye + _rig.Ahead + Vector3.Down * (CartonSpace.OutsideHeight / 2f));
        AssertBool(_rig.Hand.TryTake(pack)).IsTrue();
        await BoundedWait.SyncPhysicsFrames(2);

        var ahead = _rig.Eye + _rig.Ahead * 1.5f;
        _rig.PressQ();

        AssertAt(pack, ahead, "Q past a loose box");
    }

    [TestCase]
    public async Task AnAimedDropOverAPileStillJoinsIt()
    {
        var pile = CardBundle.Create(CardBundleKind.Pile,
            Enumerable.Range(0, 20).Select(i => new StoredCard(null, i, null)));
        _rig.Shop.GetNode("World/Cards").AddChild(pile);
        pile.GlobalPosition = new Vector3(OpenX, 0f, OpenZ);
        // The eye 0.85 m back from the pile, looking down so that the cards are laid straight above it, 1 m along
        // the view.
        await _rig.Stand(OpenX, OpenZ + 0.85f, eye => new Vector3(OpenX, eye.Y - 0.527f, OpenZ));
        _rig.HoldCards(3);

        await AimAndDrop();

        await BoundedWait.Expect(() => pile.Count == 23, "the three dropped cards joining the pile");
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task AnAimedDropOntoACardShelfStillStocksIt()
    {
        var shelf = CardShelf();
        await StandReaching(shelf, SeatOn(shelf, "TableTop/Slot2"), 1f);
        var card = _rig.HoldCards(1)[0];

        await AimAndDrop();

        await BoundedWait.Expect(() => shelf.StockedCards.Contains(card), "the dropped card landing on the shelf");
    }

    // A card put down with Q onto the card table, aimed at a place from further back, lands on the table.
    [TestCase]
    public async Task QOntoTheCardTableStillStocksIt()
    {
        var shelf = CardShelf();
        await StandReaching(shelf, SeatOn(shelf, "TableTop/Slot6"), 1.5f);
        var card = _rig.HoldCards(1)[0];

        _rig.PressQ();

        await BoundedWait.Expect(() => shelf.StockedCards.Contains(card), "the card put down landing on the shelf");
    }

    // The product shelf's lower levels lie inside its outline, between its boards: a booster pack put into one with Q
    // is not stopped in front of the shelf it is aimed into, and the level takes it into its next free seat.
    [TestCase]
    public async Task QIntoALevelBetweenTheProductShelfsBoardsStillStocksIt()
    {
        var pack = _rig.Order("booster");
        var shelf = _rig.Shop.GetNode<CardShelf>("World/Furniture/ProductShelf/Content");
        var level = shelf.GetNode<ShelfLevel>("LowerMiddleBoard");
        var seat = level.GetNode<DeckSlot>("Slot2");
        await StandReaching(shelf, seat.GlobalPosition + Vector3.Up * AboveSeat, 1.5f);
        AssertBool(_rig.Hand.TryTake(pack)).IsTrue();

        _rig.PressQ();

        await BoundedWait.Expect(() => level.Stock.Contains(pack), "the booster pack put down landing on the level");
    }

    private async Task AssertAnAimedDropLaysCardsOneMetreAhead()
    {
        var cards = _rig.HoldCards(3);
        _rig.PressRight();
        await BoundedWait.SyncPhysicsFrames(2);
        var thickness = cards[0].GetNode("Designer").Get("Thickness").AsSingle();
        var laid = _rig.Eye + _rig.Ahead;
        _rig.ReleaseRight();
        for (var i = 0; i < cards.Length; i++)
            AssertAt(cards[i], laid + Vector3.Up * (i * thickness), "an aimed drop");
    }

    private async Task<Vector3> PressAgainstTheWall()
    {
        await _rig.Stand(PressedAgainstWall, AlongWall, eye => eye + Vector3.Left);
        return _rig.Player.GlobalPosition;
    }

    private async Task AimAndDrop()
    {
        _rig.PressRight();
        await BoundedWait.SyncPhysicsFrames(2);
        _rig.ReleaseRight();
    }

    private CardShelf CardShelf() => _rig.Shop.GetNode<CardShelf>("World/Furniture/CardShelf/Content");

    // A point just above one of the shelf's seats, inside its trigger.
    private static Vector3 SeatOn(CardShelf shelf, string seat) =>
        shelf.GetNode<Node3D>(seat).GlobalPosition + Vector3.Up * AboveSeat;

    // Stands in front of the shelf (its front is its -Z side) so that a point the given distance along the view lies
    // on the seat.
    private async Task StandReaching(CardShelf shelf, Vector3 seat, float distance)
    {
        const float eyeHeight = 1.8f;
        var drop = eyeHeight - seat.Y;
        var back = Mathf.Sqrt(distance * distance - drop * drop);
        var front = -shelf.GlobalBasis.Z.Normalized();
        var stand = seat + front * back;
        await _rig.Stand(stand.X, stand.Z, _ => seat);
    }

    private async Task AssertComeToRestInFrontOfTheWall(Vector3 stood, params RigidBody3D[] bodies)
    {
        await PutDownRig.ComeToRest(bodies);
        foreach (var body in bodies)
        {
            var bounds = PutDownRig.Bounds(body);
            var found = $"{body.Name} rests at {body.GlobalPosition}, from {bounds.Position} to {bounds.End}";
            AssertBool(body.GlobalPosition.X > WallFace && bounds.Position.X > WallFace - ContactSlop)
                .OverrideFailureMessage($"behind the wall face at x {WallFace}: {found}").IsTrue();
            AssertBool(Mathf.Abs(bounds.Position.Y) < FloorSlop)
                .OverrideFailureMessage($"not on the floor: {found}").IsTrue();
        }

        var moved = _rig.Player.GlobalPosition.DistanceTo(stood);
        AssertBool(moved < ContactSlop).OverrideFailureMessage($"the player was shoved {moved} m").IsTrue();
    }

    private static void AssertAt(Node3D body, Vector3 expected, string action) =>
        AssertBool(body.GlobalPosition.DistanceTo(expected) < Exact)
            .OverrideFailureMessage($"{action} let {body.Name} go at {body.GlobalPosition}, expected {expected}")
            .IsTrue();
}
