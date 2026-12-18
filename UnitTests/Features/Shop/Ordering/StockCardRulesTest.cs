using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class StockCardRulesTest
{
    [TestCase]
    public static void AnUnlockedSellableItemReadsAddAndWorks()
    {
        var button = StockCardRules.Button(true, 40, new StockEntry("cheap", "Cheap", 40, 1), 2);

        AssertThat(button).IsEqual(new CardButton("Add", false, false));
    }

    [TestCase]
    public static void AnItemAboveTheShopLevelReadsTheLevelItNeedsAndCannotBeAdded()
    {
        var button = StockCardRules.Button(true, 60, new StockEntry("locked", "Locked", 60, 4), 2);

        AssertThat(button).IsEqual(new CardButton("Level 4", true, false));
    }

    [TestCase]
    public static void AnItemWithNoUnlockRowReadsUnavailable()
    {
        var button = StockCardRules.Button(true, 30, new StockEntry("mystery", "Mystery", 30, null), 9);

        AssertThat(button).IsEqual(new CardButton("Unavailable", true, false));
    }

    [TestCase]
    public static void AnItemWithoutASceneOrAPriceIsUnsellableAndReadsUnavailable()
    {
        var entry = new StockEntry("cheap", "Cheap", 40, 1);

        AssertThat(StockCardRules.Button(false, 40, entry, 2)).IsEqual(new CardButton("Unavailable", true, true));
        AssertThat(StockCardRules.Button(true, 0, entry, 2)).IsEqual(new CardButton("Unavailable", true, true));
        AssertBool(StockCardRules.IsSellable(true, 1)).IsTrue();
    }
}
