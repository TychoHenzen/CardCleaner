using System;
using System.Linq;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Expansion;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Tests.Features.Shop.Expansion;

[TestSuite]
public class ExpansionBookTest
{
    private const int StartingBalance = 1000;

    private static readonly ExpansionLot LotA = new("lot_a", 1, 100, "unlock_a", 40, 6, "Lot A", -8f);
    private static readonly ExpansionLot LotB = new("lot_b", 2, 200, "unlock_b", 60, 9, "Lot B", -12f);

    private static readonly IShopProgression Everything = new FakeProgression("unlock_a", "unlock_b");
    private static readonly IShopProgression Nothing = new FakeProgression();

    private static IExpansionBook NewBook() => ExpansionBooks.Create([LotA, LotB]);

    [TestCase]
    public void BuyingChargesThePriceOnceAndOwnsTheLot()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(StartingBalance);

        AssertThat(book.TryBuy("lot_a", Everything, money)).IsEqual(PurchaseOutcome.Bought);
        AssertThat(money.Balance).IsEqual(StartingBalance - 100);
        AssertThat(book.Plan.Owned.Contains("lot_a")).IsTrue();

        AssertThat(book.TryBuy("lot_a", Everything, money)).IsEqual(PurchaseOutcome.AlreadyOwned);
        AssertThat(money.Balance).IsEqual(StartingBalance - 100);
    }

    [TestCase]
    public void RefusedPurchasesChargeNothing()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(StartingBalance);

        AssertThat(book.TryBuy("lot_a", Nothing, money)).IsEqual(PurchaseOutcome.Locked);
        AssertThat(book.TryBuy("lot_b", Everything, money)).IsEqual(PurchaseOutcome.OutOfOrder);
        AssertThat(book.TryBuy("nope", Everything, money)).IsEqual(PurchaseOutcome.Unknown);

        AssertThat(money.Balance).IsEqual(StartingBalance);
        AssertThat(book.Plan.Owned.Count).IsEqual(0);
    }

    [TestCase]
    public void WithoutAProgressionServiceEveryLotIsLocked()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(StartingBalance);

        AssertThat(book.TryBuy("lot_a", null, money)).IsEqual(PurchaseOutcome.Locked);

        AssertThat(money.Balance).IsEqual(StartingBalance);
        AssertThat(book.Plan.Owned.Count).IsEqual(0);
    }

    [TestCase]
    public void OnlyTheUnlockOfThatLotOpensIt()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(StartingBalance);
        var onlyB = new FakeProgression("unlock_b");

        AssertThat(book.TryBuy("lot_a", onlyB, money)).IsEqual(PurchaseOutcome.Locked);
        AssertThat(book.TryBuy("lot_a", Everything, money)).IsEqual(PurchaseOutcome.Bought);
        AssertThat(book.TryBuy("lot_b", onlyB, money)).IsEqual(PurchaseOutcome.Bought);
    }

    [TestCase]
    public void AnUnaffordableLotChargesNothing()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(99);

        AssertThat(book.TryBuy("lot_a", Everything, money)).IsEqual(PurchaseOutcome.Unaffordable);

        AssertThat(money.Balance).IsEqual(99);
        AssertThat(book.Plan.Owned.Count).IsEqual(0);
    }

    [TestCase]
    public void WithoutAMoneyServiceNothingCanBeBought()
    {
        var book = NewBook();

        AssertThat(book.TryBuy("lot_a", Everything, null)).IsEqual(PurchaseOutcome.Unaffordable);
        AssertThat(book.Plan.Owned.Count).IsEqual(0);
    }

    [TestCase]
    public void ExtraCustomersPerDayIsTheOwnedSum()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(StartingBalance);
        book.TryBuy("lot_a", Everything, money);
        book.TryBuy("lot_b", Everything, money);

        AssertThat(book.ExtraCustomersPerDay).IsEqual(15);
    }

    [TestCase]
    public void TheOwnedLotsAreWrittenInAStableOrder()
    {
        var book = NewBook();
        var money = MoneyAccounts.Create(StartingBalance);
        book.TryBuy("lot_a", Everything, money);
        book.TryBuy("lot_b", Everything, money);

        AssertThat(book.OwnedJson()).IsEqual("[\"lot_a\",\"lot_b\"]");
    }

    [TestCase]
    public void RestoringOwnsTheKnownLotsAndReportsThemInPurchaseOrder()
    {
        var book = NewBook();

        var opened = book.Restore(["lot_b", "gone", "lot_a"]);

        AssertThat(opened).ContainsExactly("lot_a", "lot_b");
        AssertThat(book.Plan.Owned.Count).IsEqual(2);
    }

    [TestCase]
    public void RestoringReplacesWhatWasOwned()
    {
        var book = NewBook();
        book.TryBuy("lot_a", Everything, MoneyAccounts.Create(StartingBalance));

        var opened = book.Restore([]);

        AssertThat(opened.Count).IsEqual(0);
        AssertThat(book.Plan.Owned.Count).IsEqual(0);
    }

    [TestCase]
    public void RentSourceHasOneNamedLinePerOwnedLot()
    {
        var book = NewBook();
        var source = new ExpansionRentBillSource(new BookExpansion(book));
        AssertThat(source.GetBillLines(1).Count()).IsEqual(0);

        var money = MoneyAccounts.Create(StartingBalance);
        book.TryBuy("lot_a", Everything, money);
        book.TryBuy("lot_b", Everything, money);
        var lines = source.GetBillLines(1).ToList();

        AssertThat(lines.Count).IsEqual(2);
        AssertThat(lines[0].Name).IsEqual("Rent: Lot A");
        AssertThat(lines[0].Amount).IsEqual(40);
        AssertThat(lines[1].Name).IsEqual("Rent: Lot B");
        AssertThat(lines[1].Amount).IsEqual(60);
    }

    private sealed class BookExpansion(IExpansionBook book) : IShopExpansion
    {
        public ExpansionPlan Plan => book.Plan;

        public event System.Action<string>? Opened
        {
            add { }
            remove { }
        }

        public PurchaseOutcome TryBuy(string lotId) => PurchaseOutcome.Unknown;

        public int ExtraCustomersPerDay => book.ExtraCustomersPerDay;
    }

    private sealed class FakeProgression(params string[] unlocked) : IShopProgression
    {
        public int Xp => 0;

        public int Level => 1;

        public float Progress => 0;

        public bool AtMaxLevel => false;

        public event Action? ProgressChanged
        {
            add { }
            remove { }
        }

        public void AwardCheckout(int amountPaid)
        {
        }

        public bool IsUnlocked(string id) => unlocked.Contains(id);

        public int? RequiredLevel(string id) => null;
    }
}
