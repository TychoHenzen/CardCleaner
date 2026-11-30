using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Day;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class MoneyAccountTest
{
    [TestCase]
    public static void BalanceStartsAtTheStartingBalance()
    {
        AssertThat(new MoneyAccount(100).Balance).IsEqual(100);
        AssertThat(new MoneyAccount().Balance).IsEqual(IMoneyAccount.DefaultStartingBalance);
    }

    [TestCase]
    public static void TrySpendDeductsWhenAffordable()
    {
        var money = new MoneyAccount(100);

        AssertBool(money.TrySpend(40)).IsTrue();
        AssertThat(money.Balance).IsEqual(60);
    }

    [TestCase]
    public static void TrySpendSucceedsForTheExactBalance()
    {
        var money = new MoneyAccount(100);

        AssertBool(money.TrySpend(100)).IsTrue();
        AssertThat(money.Balance).IsEqual(0);
    }

    [TestCase]
    public static void TrySpendRefusesWhenUnaffordableAndKeepsTheBalance()
    {
        var money = new MoneyAccount(100);

        AssertBool(money.TrySpend(101)).IsFalse();
        AssertThat(money.Balance).IsEqual(100);
    }

    [TestCase]
    public static void TrySpendRefusesZeroAndNegativeAmounts()
    {
        var money = new MoneyAccount(100);

        AssertBool(money.TrySpend(0)).IsFalse();
        AssertBool(money.TrySpend(-5)).IsFalse();
        AssertThat(money.Balance).IsEqual(100);
    }

    [TestCase]
    public static void CanAffordRefusesNegativeAmounts()
    {
        var money = new MoneyAccount(100);

        AssertBool(money.CanAfford(100)).IsTrue();
        AssertBool(money.CanAfford(0)).IsTrue();
        AssertBool(money.CanAfford(101)).IsFalse();
        AssertBool(money.CanAfford(-1)).IsFalse();
    }

    [TestCase]
    public static void AddIncreasesTheBalanceAndIgnoresNonPositiveAmounts()
    {
        var money = new MoneyAccount(100);

        money.Add(25);
        money.Add(-10);
        money.Add(0);

        AssertThat(money.Balance).IsEqual(125);
    }

    [TestCase]
    public static void BalanceChangedReportsTheNewBalanceOnlyOnRealChanges()
    {
        var money = new MoneyAccount(100);
        var seen = new List<int>();
        money.BalanceChanged += seen.Add;

        money.TrySpend(30);
        money.TrySpend(1000);
        money.Add(5);
        money.Add(0);

        AssertThat(seen).ContainsExactly(70, 75);
    }

    [TestCase]
    public static void SaveThenLoadRestoresBalance()
    {
        var money = new MoneyAccount(100);
        money.Add(77);
        var save = new NodeSave();
        money.Save(save);

        var restored = new MoneyAccount(100);
        var seen = new List<int>();
        restored.BalanceChanged += seen.Add;
        restored.Load(save);

        AssertThat(restored.Balance).IsEqual(177);
        AssertThat(seen).ContainsExactly(177);
    }

    [TestCase]
    public static void LoadWithoutBalanceKeepsTheStartingBalance()
    {
        var restored = new MoneyAccount(100);

        restored.Load(new NodeSave());

        AssertThat(restored.Balance).IsEqual(100);
    }

    [TestCase]
    public static void LoadClampsANegativeOrHugeBalance()
    {
        var negative = new NodeSave();
        negative.SetOrAddProperty("balance", -40L);
        var huge = new NodeSave();
        huge.SetOrAddProperty("balance", long.MaxValue);
        var fromNegative = new MoneyAccount(100);
        var fromHuge = new MoneyAccount(100);

        fromNegative.Load(negative);
        fromHuge.Load(huge);

        AssertThat(fromNegative.Balance).IsEqual(0);
        AssertThat(fromHuge.Balance).IsEqual(int.MaxValue);
    }
}
