using CardCleaner.Scripts.Features.Shop.Shelves;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Shelves;

[TestSuite]
public class ShelfKindRulesTest
{
    [TestCase]
    public void OnlyAStorageRackJoinsTheStorageGroup()
    {
        AssertThat(ShelfKindRules.GroupFor(ShelfKind.StorageRack)).IsEqual(ShelfKindRules.StorageGroupName);
        AssertThat(ShelfKindRules.GroupFor(ShelfKind.CardShelf)).IsEqual(ShelfKindRules.SalesGroupName);
        AssertThat(ShelfKindRules.GroupFor(ShelfKind.ProductShelf)).IsEqual(ShelfKindRules.SalesGroupName);
        AssertThat(ShelfKindRules.IsStorage(ShelfKind.StorageRack)).IsTrue();
        AssertThat(ShelfKindRules.IsStorage(ShelfKind.ProductShelf)).IsFalse();
    }

    [TestCase]
    public void TheEditorRevertsOnlyTheKindProperty()
    {
        AssertThat(ShelfKindRules.RevertsProperty("Kind")).IsTrue();
        AssertThat(ShelfKindRules.RevertsProperty("Mass")).IsFalse();
        AssertThat(ShelfKindRules.DefaultKind).IsEqual(ShelfKind.CardShelf);
    }

    [TestCase]
    public void AShelfNeedsAFootprintBoxOnlyWithCollidersAndNoBoxYet()
    {
        AssertThat(ShelfKindRules.NeedsFootprint(2, false)).IsTrue();
        AssertThat(ShelfKindRules.NeedsFootprint(0, false)).IsFalse();
        AssertThat(ShelfKindRules.NeedsFootprint(2, true)).IsFalse();
    }

    [TestCase]
    public void TheFootprintIsTheBoxOverEveryCollider()
    {
        var merged = ShelfKindRules.Merged([new Aabb(Vector3.Zero, Vector3.One), new Aabb(new Vector3(0f, 2f, 0f),
            Vector3.One)]);

        AssertThat(merged!.Value.Size).IsEqual(new Vector3(1f, 3f, 1f));
    }
}
