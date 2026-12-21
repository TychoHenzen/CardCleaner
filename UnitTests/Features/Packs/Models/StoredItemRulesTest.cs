using CardCleaner.Scripts.Features.Packs.Models;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class StoredItemRulesTest
{
    [TestCase]
    public static void ACardIsAlwaysKept()
    {
        AssertThat(StoredItemRules.ShapeOf(true, null, false)).IsEqual(ItemShape.Card);
    }

    [TestCase]
    public static void AWholeBoosterOrBoosterBoxIsKeptInItsShape()
    {
        AssertThat(StoredItemRules.ShapeOf(false, CardContainerKind.Booster, true)).IsEqual(ItemShape.Booster);
        AssertThat(StoredItemRules.ShapeOf(false, CardContainerKind.Pack, true)).IsEqual(ItemShape.Pack);
    }

    [TestCase]
    public static void ABrokenContainerACardboardBoxAndAnythingElseIsNotKept()
    {
        AssertThat(StoredItemRules.ShapeOf(false, CardContainerKind.Booster, false)).IsNull();
        AssertThat(StoredItemRules.ShapeOf(false, CardContainerKind.Pack, false)).IsNull();
        AssertThat(StoredItemRules.ShapeOf(false, CardContainerKind.Box, true)).IsNull();
        AssertThat(StoredItemRules.ShapeOf(false, null, true)).IsNull();
    }

    [TestCase]
    public static void ASealedCardboardBoxIsMovedAsARecordThoughNoBoxKeepsIt()
    {
        AssertThat(StoredItemRules.IsRecorded(false, CardContainerKind.Box, false, true)).IsTrue();
        AssertThat(StoredItemRules.IsRecorded(false, CardContainerKind.Box, false, false)).IsFalse();
        AssertThat(StoredItemRules.IsRecorded(true, null, false, false)).IsTrue();
        AssertThat(StoredItemRules.IsRecorded(false, CardContainerKind.Pack, true, false)).IsTrue();
        AssertThat(StoredItemRules.IsRecorded(false, CardContainerKind.Pack, false, true)).IsFalse();
        AssertThat(StoredItemRules.IsRecorded(false, null, false, false)).IsFalse();
    }

    [TestCase]
    public static void AContainerIsWholeWhileUnopenedShutAndBuiltFromASceneFile()
    {
        AssertThat(StoredItemRules.IsWhole(false, false, true)).IsTrue();
        AssertThat(StoredItemRules.IsWhole(true, false, true)).IsFalse();
        AssertThat(StoredItemRules.IsWhole(false, true, true)).IsFalse();
        AssertThat(StoredItemRules.IsWhole(false, false, false)).IsFalse();
    }
}
