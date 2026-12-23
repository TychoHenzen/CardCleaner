using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Tests.Features.Shop.Progression;

[TestSuite]
public class XpLedgerTest
{
    [TestCase]
    public void FreshLedgerStartsAtLevelOneWithNoXp()
    {
        IXpLedger ledger = XpLedgers.Create();

        AssertThat(ledger.Xp).IsEqual(0);
        AssertThat(ledger.Level).IsEqual(1);
        AssertThat(ledger.Progress).IsEqual(0f);
        AssertBool(ledger.AtMaxLevel).IsFalse();
    }

    [TestCase]
    public void AwardingACheckoutAddsItsXpAndReturnsIt()
    {
        IXpLedger ledger = XpLedgers.Create();

        AssertThat(ledger.AwardCheckout(500)).IsEqual(50);

        AssertThat(ledger.Xp).IsEqual(50);
        AssertThat(ledger.Level).IsEqual(2);
    }

    [TestCase]
    public void ANonPositiveCheckoutEarnsNothing()
    {
        IXpLedger ledger = XpLedgers.Create();

        AssertThat(ledger.AwardCheckout(0)).IsEqual(0);
        AssertThat(ledger.AwardCheckout(-5)).IsEqual(0);

        AssertThat(ledger.Xp).IsEqual(0);
    }

    [TestCase]
    public void LevelTwoItemUnlocksExactlyAtItsThreshold()
    {
        IXpLedger ledger = XpLedgers.Create();

        ledger.AwardCheckout(490);
        AssertBool(ledger.IsUnlocked("bulk_packing_station")).IsFalse();

        ledger.AwardCheckout(10);
        AssertBool(ledger.IsUnlocked("bulk_packing_station")).IsTrue();
    }

    [TestCase]
    public void UnknownIdIsLockedAndHasNoRequiredLevel()
    {
        IXpLedger ledger = XpLedgers.Create();

        AssertBool(ledger.IsUnlocked("nope")).IsFalse();
        AssertThat(ledger.RequiredLevel("nope")).IsNull();
    }

    [TestCase]
    public void LevelOneItemIsUnlockedFromTheStart()
    {
        IXpLedger ledger = XpLedgers.Create();

        AssertThat(ledger.RequiredLevel("shelf_unit")).IsEqual(1);
        AssertBool(ledger.IsUnlocked("shelf_unit")).IsTrue();
    }

    [TestCase]
    public void ReachingTheTopLevelStopsTheCurveThere()
    {
        IXpLedger ledger = XpLedgers.Create();

        ledger.AwardCheckout(5000);
        AssertThat(ledger.Xp).IsEqual(500);
        AssertBool(ledger.AtMaxLevel).IsTrue();

        ledger.AwardCheckout(5000);
        AssertThat(ledger.Level).IsEqual(5);
    }

    [TestCase]
    public void RestoreSetsTheTotalAndClampsIt()
    {
        IXpLedger ledger = XpLedgers.Create();

        ledger.Restore(120);
        AssertThat(ledger.Level).IsEqual(2);

        ledger.Restore(-40);
        AssertThat(ledger.Xp).IsEqual(0);

        ledger.Restore(int.MaxValue);
        AssertThat(ledger.Xp).IsEqual(XpSaveFormat.MaxXp);
    }

    [TestCase]
    public void AwardNearTheCeilingNeverOverflows()
    {
        IXpLedger ledger = XpLedgers.Create();
        ledger.Restore(XpSaveFormat.MaxXp);

        ledger.AwardCheckout(100000);

        AssertThat(ledger.Xp).IsEqual(XpSaveFormat.MaxXp);
    }
}
