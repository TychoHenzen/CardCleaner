using CardCleaner.Scripts.Features.Shop.Restocking;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>When the restocker unpacks a box at a product shelf, and when it leaves the box alone.</summary>
[TestSuite]
public class RestockerBrainUnpackTest : RestockerBrainTestBase
{
    [TestCase]
    public void A_box_is_unpacked_at_the_shelf_when_enough_seats_are_free()
    {
        OfferBox(products: 8, seats: 8);
        _brain.Advance(Tick);
        _world.Arrive();
        _world.CarriedProducts = 8;

        _world.Arrive();

        AssertThat(_world.Count("unpack")).IsEqual(1);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void A_box_is_not_unpacked_when_the_levels_were_stocked_on_the_walk()
    {
        OfferBox(products: 8, seats: 8);
        _brain.Advance(Tick);
        _world.Arrive();
        _world.CarriedProducts = 8;
        _world.SlotList.Clear();
        _world.SlotList.Add(new FreeSlot(0, 0, ShelfKind.ProductShelf, null, 7));

        _world.Arrive();

        AssertThat(_world.Count("unpack")).IsEqual(0);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);
    }

    [TestCase]
    public void A_box_is_not_unpacked_when_its_shelf_is_gone()
    {
        OfferBox(products: 8, seats: 8);
        _brain.Advance(Tick);
        _world.Arrive();
        _world.ShelfIsThere = false;

        _world.Arrive();

        AssertThat(_world.Count("unpack")).IsEqual(0);
    }

    [TestCase]
    public void The_unpack_threshold_follows_the_setting_and_a_box_below_it_is_left_alone()
    {
        OfferBox(products: 8, seats: 7);
        _brain.Advance(Tick);
        AssertThat(_brain.Phase).IsEqual(RestockerPhase.Idle);

        _brain.BoxUnpackThreshold = 7;
        _brain.Advance(Tick);

        AssertThat(_brain.Phase).IsEqual(RestockerPhase.ToSource);
    }

    private void OfferBox(int products, int seats)
    {
        _world.SourceList.Add(new StockSource(0, StockKind.Box, true, 1f, products));
        _world.SlotList.Add(new FreeSlot(0, 0, ShelfKind.ProductShelf, null, seats));
    }
}
