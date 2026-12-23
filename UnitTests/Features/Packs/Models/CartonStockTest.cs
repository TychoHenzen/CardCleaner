using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class CartonStockTest
{
    private const string PackScene = "res://Scenes/Shop/Items/Pack.tscn";
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";
    private const ulong BoxSeed = 4242;

    private static ICartonStock Stock(IReadOnlyList<StoredItem>? items = null, ulong? seed = BoxSeed,
        string? scene = PackScene, List<string>? draws = null)
    {
        var stock = CartonStocks.Create(() => scene, () =>
        {
            draws?.Add("seed");
            return seed;
        });
        stock.Restore(items);
        return stock;
    }

    private static StoredCard Card(int look) => new(null, look, null);

    [TestCase]
    public static void AFreshBoxHoldsEightUnseededBoosterBoxesAndLookingDrawsNoSeed()
    {
        var draws = new List<string>();
        var stock = Stock(null, draws: draws);

        AssertThat(stock.IsFresh).IsTrue();
        AssertThat(stock.Count).IsEqual(CardContainerLayout.ItemsPerContainer);
        AssertThat(stock.PeekLast(static _ => true))
            .IsEqual(new StoredContainer(PackScene, CardContainerKind.Pack, null, null));
        AssertThat(stock.PeekLast(static item => item is StoredCard)).IsNull();
        AssertThat(stock.TakeLast(static item => item is StoredCard, static _ => true)).IsNull();
        AssertThat(stock.SavedItems).IsNull();
        AssertThat(stock.IsFresh).IsTrue();
        AssertThat(draws.Count).IsEqual(0);
    }

    [TestCase]
    public static void ThePacksOfAFreshBoxGetTheirSeedsFromTheBoxSeedWhenFirstTaken()
    {
        var stock = Stock();

        var take = stock.TakeLast(static _ => true, static _ => true);

        // The last one in comes out first, so the first taken has child seed 0.
        AssertThat(take!.Item).IsEqual(new StoredContainer(PackScene, CardContainerKind.Pack,
            ContainerSeeds.ChildSeed(BoxSeed, 0), null));
        AssertThat(stock.IsFresh).IsFalse();
        AssertThat(stock.Count).IsEqual(CardContainerLayout.ItemsPerContainer - 1);
        AssertThat(stock.SavedItems!.Count).IsEqual(CardContainerLayout.ItemsPerContainer - 1);
    }

    [TestCase]
    public static void ABoxWithNoSceneOrNoSeedStillPacksWhatItCan()
    {
        AssertThat(Stock(null, scene: null).Count).IsEqual(0);
        AssertThat(Stock(null, seed: null).Count).IsEqual(CardContainerLayout.ItemsPerContainer);
    }

    [TestCase]
    public static void AnOpenBoxAsAStoreGivesBackTheLastRecordPutInFirst()
    {
        var stock = Stock([]);
        var first = new StoredCard(null, 1, 3);
        var second = new StoredContainer(BoosterScene, CardContainerKind.Booster, 9, 4);

        AssertThat(stock.Put(first, true) && stock.Put(second, true)).IsTrue();

        AssertThat(stock.Count).IsEqual(2);
        AssertThat(stock.PeekLast(static _ => true)).IsEqual(second);
        AssertThat(stock.TakeLast(static _ => true, static _ => true)!.Item).IsEqual(second);
        AssertThat(stock.TakeLast(static _ => true, static _ => true)!.Item).IsEqual(first);
        AssertThat(stock.TakeLast(static _ => true, static _ => true)).IsNull();
        AssertThat(stock.PeekLast(static _ => true)).IsNull();
    }

    [TestCase]
    public static void AShutBoxTakesNothingAndNoBoxTakesACardboardBox()
    {
        var stock = Stock([]);
        var box = new StoredBox(BoxScene, 1, null, false);

        AssertThat(stock.CanPut(Card(1), false) || stock.Put(Card(1), false)).IsFalse();
        AssertThat(stock.CanPut(Card(1), true)).IsTrue();
        AssertThat(stock.CanPut(box, true)).IsFalse();
        AssertThat(stock.Put(box, true)).IsFalse();
        AssertThat(stock.Count).IsEqual(0);
    }

    [TestCase]
    public static void AnOpenBoxTakesAtLeast512CardsPutInOneAtATime()
    {
        var stock = Stock([]);

        var put = 0;
        while (put < 1000 && stock.Put(Card(put), true))
            put++;

        AssertThat(put).IsGreaterEqual(512);
        AssertThat(stock.Count).IsEqual(put);
        AssertThat(stock.PeekLast(static _ => true)).IsEqual(Card(put - 1));
    }

    [TestCase]
    public static void ATakeGivesOutTheLastItemATargetAcceptsAndKeepsTheRest()
    {
        var pack = new StoredContainer(PackScene, CardContainerKind.Pack, 5, 7);
        var stock = Stock([pack, Card(2), Card(2)]);

        AssertThat(stock.PeekLast(static item => item is StoredContainer)).IsEqual(pack);
        var take = stock.TakeLast(static item => item is StoredContainer, static _ => true);

        AssertThat(take!.Item).IsEqual(pack);
        AssertThat(take.Spilled.Count).IsEqual(0);
        AssertThat(stock.Items.SequenceEqual([Card(2), Card(2)])).IsTrue();
    }

    [TestCase]
    public static void ATargetThatRefusesAnItemOfAFreshBoxLeavesItsPacksInPlaceWithTheSeedDrawn()
    {
        var draws = new List<string>();
        var stock = Stock(null, draws: draws);

        AssertThat(stock.TakeLast(static _ => true, static _ => false)).IsNull();

        // give is asked about the seeded item, so the seed is drawn once and stays drawn, and no pack leaves.
        AssertThat(draws.Count).IsEqual(1);
        AssertThat(stock.IsFresh).IsFalse();
        AssertThat(stock.Count).IsEqual(CardContainerLayout.ItemsPerContainer);
        AssertThat(stock.PeekLast(static _ => true)).IsEqual(new StoredContainer(PackScene, CardContainerKind.Pack,
            ContainerSeeds.ChildSeed(BoxSeed, 0), null));
    }

    [TestCase]
    public static void ATargetThatRefusesTheItemTakesNothingOutOfTheBox()
    {
        var stock = Stock([Card(1), Card(2)]);

        AssertThat(stock.TakeLast(static _ => true, static _ => false)).IsNull();

        AssertThat(stock.Items.SequenceEqual([Card(1), Card(2)])).IsTrue();
    }

    [TestCase]
    public static void ABodyThatFoundNoRoomIsNotAskedForItsRecordAgainUntilTheBoxChanges()
    {
        var stock = Stock([]);
        while (stock.Put(Card(0), true))
        {
        }

        var asked = 0;
        StoredItem Record()
        {
            asked++;
            return Card(1);
        }

        AssertThat(stock.TryAdmit(7, ItemShape.Card, Record)).IsFalse();
        AssertThat(stock.TryAdmit(7, ItemShape.Card, Record)).IsFalse();
        AssertThat(asked).IsEqual(0);

        stock.TakeLast(static _ => true, static _ => true);
        AssertThat(stock.TryAdmit(7, ItemShape.Card, Record)).IsTrue();
        AssertThat(asked).IsEqual(1);
    }

    [TestCase]
    public static void AnAdmittedBodyDrawsTheBoxSeedBeforeItsOwnRecord()
    {
        var order = new List<string>();
        var stock = Stock(null, draws: order);

        var admitted = stock.TryAdmit(1, ItemShape.Card, () =>
        {
            order.Add("record");
            return Card(1);
        });

        AssertThat(admitted).IsTrue();
        AssertThat(order.ToArray()).ContainsExactly("seed", "record");
    }

    [TestCase]
    public static void ARestoreThatNoLongerFitsLeavesTheExtraItemsOutAndShowsTheRest()
    {
        var shown = new List<BoxContents>();
        var stock = Stock([]);
        stock.Changed += shown.Add;
        var tooMany = Enumerable.Range(0, 600).Select(i => (StoredItem)Card(i)).ToList();

        stock.Restore(tooMany);

        AssertThat(stock.Count).IsLess(600);
        AssertThat(stock.Count).IsGreaterEqual(512);
        AssertThat(shown.Count).IsEqual(1);
        AssertThat(shown[0].Count).IsEqual(stock.Count);
    }

    [TestCase]
    public static void ARestoreWithNoItemsMakesTheBoxFreshAgain()
    {
        var stock = Stock([Card(1)]);

        stock.Restore(null);

        AssertThat(stock.IsFresh).IsTrue();
        AssertThat(stock.Count).IsEqual(CardContainerLayout.ItemsPerContainer);
    }

    [TestCase]
    public static void EveryChangeToTheContentsIsAnnouncedWithWhatTheBoxNowShows()
    {
        var stock = Stock([]);
        var shown = new List<int>();
        stock.Changed += contents => shown.Add(contents.Count);

        stock.Put(Card(1), true);
        stock.Put(Card(2), true);
        stock.TakeLast(static _ => true, static _ => true);

        AssertThat(shown.ToArray()).ContainsExactly(1, 2, 1);
    }

    [TestCase]
    public static void ALaterItemThatNoLongerFitsAfterTheRestIsPackedAgainComesBackSpilled()
    {
        // A booster box lies beside cards first; taking the card under a later booster box repacks the rest.
        var stock = Stock([Card(1), new StoredContainer(PackScene, CardContainerKind.Pack, 1, null), Card(2)]);

        var take = stock.TakeLast(item => item == Card(1), static _ => true);

        AssertThat(take!.Item).IsEqual(Card(1));
        AssertThat(stock.Count + take.Spilled.Count).IsEqual(2);
    }

    [TestCase]
    public static void TheNextStoreIsTheFirstOneThatTakesTheLastItemAnyStoreTakes()
    {
        var stock = Stock([new StoredContainer(PackScene, CardContainerKind.Pack, 5, null), Card(1)]);
        var stores = new[] { "boosters", "cards", "also cards" };

        // The last item is a card, so the first store that takes a card gets it.
        var next = stock.NextStore(stores, static (store, item) => store.EndsWith("cards") && item is StoredCard);
        AssertThat(next).IsEqual(1);

        // No store takes a card, so the search goes on to the booster box underneath.
        var packOnly = stock.NextStore(stores,
            static (store, item) => store == "also cards" && item is StoredContainer);
        AssertThat(packOnly).IsEqual(2);

        AssertThat(stock.NextStore(stores, static (_, _) => false)).IsEqual(-1);
    }

    [TestCase]
    public static void TheBoxCountsTheItemsATargetTakes()
    {
        var stock = Stock([Card(1), Card(2), new StoredContainer(BoosterScene, CardContainerKind.Booster, 1, null)]);

        AssertThat(stock.CountOf(static item => item is StoredCard)).IsEqual(2);
    }
}
