using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Expansion;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Tests.Features.Shop.Expansion;

[TestSuite]
public class ExpansionsSheetTest
{
    private static readonly ExpansionLot LotA = new("lot_a", 1, 100, "unlock_a", 40, 6, "Lot A", -8f);
    private static readonly ExpansionLot LotB = new("lot_b", 2, 200, "unlock_b", 60, 9, "Lot B", -12f);

    private static ExpansionPlan Plan(params string[] owned) =>
        new([LotA, LotB], new HashSet<string>(owned, StringComparer.Ordinal));

    [TestCase]
    public void EachLotCardListsItsFiguresAndState()
    {
        var rows = ExpansionsSheet.Rows(Plan(), new FakeProgression(level: 9));

        AssertThat(rows.Count).IsEqual(2);
        AssertThat(rows[0].Lines).ContainsExactly("Lot A", "Price 100", "Rent 40", "+6 customers", "Next");
        AssertThat(rows[1].Lines).ContainsExactly("Lot B", "Price 200", "Rent 60", "+9 customers", "After Lot A");
    }

    [TestCase]
    public void OnlyTheNextLotOffersBuy()
    {
        var rows = ExpansionsSheet.Rows(Plan(), new FakeProgression(level: 9));

        AssertThat(rows[0].CanBuy).IsTrue();
        AssertThat(rows[1].CanBuy).IsFalse();
        AssertThat(rows[0].Lot).IsSame(LotA);
    }

    [TestCase]
    public void AnOwnedLotReadsOwnedAndOffersNoBuy()
    {
        var rows = ExpansionsSheet.Rows(Plan("lot_a"), new FakeProgression(level: 1));

        AssertThat(rows[0].Lines[^1]).IsEqual("Owned");
        AssertThat(rows[0].CanBuy).IsFalse();
        AssertThat(rows[1].CanBuy).IsTrue();
    }

    [TestCase]
    public void ALockedLotNamesTheLevelItNeeds()
    {
        var rows = ExpansionsSheet.Rows(Plan(), new FakeProgression(level: 1, requires: 3));

        AssertThat(rows[0].Lines[^1]).IsEqual("Locked level 3");
    }

    [TestCase]
    public void ALotWithNoUnlockRowOrNoProgressionReadsPlainlyLocked()
    {
        AssertThat(ExpansionsSheet.Rows(Plan(), new FakeProgression(level: 1, requires: null))[0].Lines[^1])
            .IsEqual("Locked");
        AssertThat(ExpansionsSheet.Rows(Plan(), null)[0].Lines[^1]).IsEqual("Locked");
    }

    [TestCase]
    public void EachOutcomeHasItsOwnMessage()
    {
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.Bought, LotA, null))
            .IsEqual("Bought Lot A. Its wall is open.");
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.OutOfOrder, LotA, null))
            .IsEqual("Buy the earlier lots first.");
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.Locked, LotA, 3))
            .IsEqual("Reach shop level 3 to buy Lot A.");
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.Locked, LotA, null))
            .IsEqual("Lot A is not open to buy yet.");
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.Unaffordable, LotA, null))
            .IsEqual("Not enough money: 100 needed.");
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.AlreadyOwned, LotA, null))
            .IsEqual("Lot A is already owned.");
        AssertThat(ExpansionsSheet.MessageFor(PurchaseOutcome.Unknown, LotA, null)).IsEqual("That lot does not exist.");
    }

    private sealed class FakeProgression(int level, int? requires = 1) : IShopProgression
    {
        public int Xp => 0;

        public int Level => level;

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

        public bool IsUnlocked(string id) => requires is { } required && level >= required;

        public int? RequiredLevel(string id) => requires;
    }
}
