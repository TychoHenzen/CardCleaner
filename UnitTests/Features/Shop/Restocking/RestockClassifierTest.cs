using CardCleaner.Scripts.Features.Shop.Restocking;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Tests.Features.Shop.Restocking;

/// <summary>Which containers the restocker may fetch, judged from what the scan read off them.</summary>
[TestSuite]
public class RestockClassifierTest
{
    private static ContainerFacts Loose() => new(false, false, false, 1, ContainerSeat.None, false, true);

    [TestCase]
    public void A_pack_on_a_storage_rack_seat_is_a_rack_source()
    {
        var facts = Loose() with { Seat = ContainerSeat.StorageRack };

        AssertThat(RestockClassifier.Classify(facts)).IsEqual(true);
    }

    [TestCase]
    public void A_loose_pack_near_a_shelf_is_a_floor_source()
    {
        AssertThat(RestockClassifier.Classify(Loose())).IsEqual(false);
    }

    [TestCase]
    public void A_loose_pack_far_from_every_shelf_is_skipped()
    {
        AssertThat(RestockClassifier.Classify(Loose() with { NearShelf = false })).IsNull();
    }

    [TestCase]
    public void A_frozen_loose_pack_is_skipped()
    {
        AssertThat(RestockClassifier.Classify(Loose() with { Frozen = true })).IsNull();
    }

    [TestCase]
    public void A_pack_on_a_seat_that_is_not_a_storage_rack_is_skipped()
    {
        AssertThat(RestockClassifier.Classify(Loose() with { Seat = ContainerSeat.Elsewhere })).IsNull();
    }

    [TestCase]
    public void A_frozen_pack_on_a_rack_seat_is_still_a_rack_source()
    {
        var facts = Loose() with { Seat = ContainerSeat.StorageRack, Frozen = true, NearShelf = false };

        AssertThat(RestockClassifier.Classify(facts)).IsEqual(true);
    }

    [TestCase]
    public void Opened_held_carried_and_empty_containers_are_skipped()
    {
        AssertThat(RestockClassifier.Classify(Loose() with { Opened = true })).IsNull();
        AssertThat(RestockClassifier.Classify(Loose() with { Held = true })).IsNull();
        AssertThat(RestockClassifier.Classify(Loose() with { InHand = true })).IsNull();
        AssertThat(RestockClassifier.Classify(Loose() with { Products = 0 })).IsNull();
    }

    [TestCase]
    public void A_rack_pack_that_is_held_or_empty_is_skipped()
    {
        var onRack = Loose() with { Seat = ContainerSeat.StorageRack };

        AssertThat(RestockClassifier.Classify(onRack with { Held = true })).IsNull();
        AssertThat(RestockClassifier.Classify(onRack with { Products = 0 })).IsNull();
    }

    [TestCase]
    public void Only_packs_and_boosters_count_as_products_in_a_box()
    {
        AssertBool(RestockClassifier.CountsAsProduct(StockKind.Pack)).IsTrue();
        AssertBool(RestockClassifier.CountsAsProduct(StockKind.Booster)).IsTrue();
        AssertBool(RestockClassifier.CountsAsProduct(StockKind.Card)).IsFalse();
        AssertBool(RestockClassifier.CountsAsProduct(StockKind.Box)).IsFalse();
    }

    [TestCase]
    public void A_carried_container_is_a_source_only_while_it_holds_products()
    {
        AssertBool(RestockClassifier.CarriedIsSource(1)).IsTrue();
        AssertBool(RestockClassifier.CarriedIsSource(0)).IsFalse();
    }
}
