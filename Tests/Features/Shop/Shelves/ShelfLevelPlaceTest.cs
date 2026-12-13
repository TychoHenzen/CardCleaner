using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Shelves;

/// <summary>
///     Each seat of the card display is a place of its own (#691), in a bare world: a card taken by hand from the
///     middle leaves its place empty and every later card stays where it lies, a card is taken from and put into one
///     named place, and a card with no aimed place goes into the first empty place, so a gap is filled before the row
///     grows.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShelfLevelPlaceTest : ShelfLevelTestBase
{
    // E3 (#691): a card taken by hand from the middle of the card display leaves its place empty. The cards after it
    // stay in their places, so a card never moves under the player's aim.
    [TestCase]
    public async Task TheCardDisplayKeepsEveryCardInItsPlaceWhenOneIsTakenFromTheMiddle()
    {
        var level = Shelf(CardShelfScene).Levels.First();
        foreach (var febris in new[] { 0.25f, 0.5f, 0.75f })
            AssertBool(level.Put(Card(febris))).IsTrue();
        var first = level.Seats[0].Cards.Single();
        var middle = level.Seats[1].Cards.Single();
        var last = level.Seats[2].Cards.Single();

        // Away from the board at once, as a hand takes it, so no trigger reports it landing on the level again.
        middle.Reparent(_world);
        middle.GlobalPosition = new Vector3(30f, 5f, 30f);
        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;

        AssertThat(level.Count).IsEqual(2);
        AssertBool(level.Seats[0].Cards.SingleOrDefault() == first).IsTrue();
        AssertBool(level.Seats[1].HasCards).IsFalse();
        AssertBool(level.Seats[2].Cards.SingleOrDefault() == last).IsTrue();
        AssertBool(level.Last == last).IsTrue();
    }

    // E3 (#691), through the place's store: taking the card of place 2 hands back that card's record and nothing else.
    [TestCase]
    public async Task TakingFromAPlaceGivesBackThatPlacesCardAndLeavesTheOthers()
    {
        var shelf = Shelf(CardShelfScene);
        var level = shelf.Levels.First();
        foreach (var febris in new[] { 0.25f, 0.5f, 0.75f, 1f })
            AssertBool(level.Put(Card(febris))).IsTrue();
        var kept = new[] { 0, 2, 3 }.Select(i => level.Seats[i].Cards.Single()).ToArray();
        var second = PlaceOf(shelf, 1);

        AssertBool(second.Peek() is StoredCard { Signature: { } peeked } && peeked.Elements[1] == 0.5f).IsTrue();
        var taken = second.TakeLast();

        AssertBool(taken is StoredCard { Signature: { } signature } && signature.Elements[1] == 0.5f).IsTrue();
        AssertBool(new[] { 0, 2, 3 }.Select(i => level.Seats[i].Cards.SingleOrDefault()).SequenceEqual(kept)).IsTrue();
        AssertBool(level.Seats[1].HasCards).IsFalse();
        AssertObject(second.Peek()).IsNull();
        AssertObject(second.TakeLast()).IsNull();
        await BoundedWait.ForQueuedFrees();
    }

    // E4 (#691): a card put into place 3 lies in place 3, and places 1 and 2 stay empty. A place that holds a card
    // takes no second one.
    [TestCase]
    public void PuttingIntoAPlacePutsTheCardThereAndNoWhereElse()
    {
        var shelf = Shelf(CardShelfScene);
        var level = shelf.Levels.First();
        var third = PlaceOf(shelf, 2);

        AssertBool(third.CanPut(Card(0.25f))).IsTrue();
        AssertBool(third.Put(Card(0.25f))).IsTrue();

        AssertBool(level.Seats.Select(seat => seat.HasCards).SequenceEqual(
            [false, false, true, false, false, false, false, false])).IsTrue();
        AssertThat(third.Count).IsEqual(1);
        AssertBool(third.CanPut(Card(0.5f))).IsFalse();
        AssertBool(third.Put(Card(0.5f))).IsFalse();
        AssertThat(level.Count).IsEqual(1);
    }

    // A card with no aim at a place (a dropped card, the restocker, an unpacked box) goes into the first empty place,
    // so a gap is filled before the row grows (the issue's second design decision).
    [TestCase]
    public async Task ACardWithNoAimedPlaceFillsTheFirstGapBeforeTheRowGrows()
    {
        var shelf = Shelf(CardShelfScene);
        var level = shelf.Levels.First();
        foreach (var febris in new[] { 0.25f, 0.5f, 0.75f })
            AssertBool(level.Put(Card(febris))).IsTrue();
        AssertObject(PlaceOf(shelf, 1).TakeLast()).IsNotNull();

        AssertBool(level.Put(Card(1f))).IsTrue();

        AssertBool(level.Seats.Take(3).All(seat => seat.HasCards)).IsTrue();
        AssertBool(level.Seats.Skip(3).Any(seat => seat.HasCards)).IsFalse();
        await BoundedWait.ForQueuedFrees();
    }

    // The store of one place of the card table, the one a click on that place moves cards through.
    private static ShelfLevelTarget.PlaceStore PlaceOf(CardShelf shelf, int index) =>
        shelf.TargetOf(shelf.Levels.First().Seats[index])!.Place!;
}
