using System.Collections.Generic;
using Godot;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Expansion;

namespace CardCleaner.Tests.Features.Shop.Expansion;

[TestSuite]
[RequireGodotRuntime]
public class ShopExpansionServiceTest
{
    private const int StartingBalance = 1000;
    private const string ShippedLotsPath = "res://Data/Shop/ExpansionLots.tres";

    private Node3D _world = null!;
    private IMoneyAccount _money = null!;
    private ShopExpansionService _expansion = null!;

    [BeforeTest]
    public void Setup()
    {
        _world = new Node3D();
        AddNode(_world);

        _money = new MoneyAccount(StartingBalance);
        _expansion = new ShopExpansionService
        {
            Catalog = new ExpansionLotCatalog
            {
                Lots =
                [
                    new ExpansionLotData
                    {
                        Id = "lot_a", Order = 1, Price = 100, UnlockId = "unlock_a", DailyRent = 40,
                        ExtraCustomers = 6, DisplayName = "Lot A", StorefrontMinX = -8f,
                    },
                    new ExpansionLotData
                    {
                        Id = "lot_b", Order = 2, Price = 200, UnlockId = "unlock_b", DailyRent = 60,
                        ExtraCustomers = 9, DisplayName = "Lot B", StorefrontMinX = -12f,
                    },
                ],
            },
            Money = _money,
            Progression = new OpenProgression(),
        };
        _world.AddChild(_expansion);
    }

    [TestCase]
    public void TryBuyChargesThePriceOnceAndRaisesOpenedOnce()
    {
        var opened = new List<string>();
        _expansion.Opened += opened.Add;

        AssertThat(_expansion.TryBuy("lot_a")).IsEqual(PurchaseOutcome.Bought);
        AssertThat(_money.Balance).IsEqual(StartingBalance - 100);
        AssertThat(opened).IsEqual(new List<string> { "lot_a" });

        AssertThat(_expansion.TryBuy("lot_a")).IsEqual(PurchaseOutcome.AlreadyOwned);
        AssertThat(_money.Balance).IsEqual(StartingBalance - 100);
        AssertThat(opened.Count).IsEqual(1);
    }

    [TestCase]
    public void WithoutAProgressionServiceEveryPurchaseIsLocked()
    {
        _expansion.Progression = null;

        AssertThat(_expansion.TryBuy("lot_a")).IsEqual(PurchaseOutcome.Locked);

        AssertThat(_money.Balance).IsEqual(StartingBalance);
    }

    [TestCase]
    public void ExtraCustomersPerDayIsTheOwnedSum()
    {
        _expansion.TryBuy("lot_a");
        _expansion.TryBuy("lot_b");

        AssertThat(_expansion.ExtraCustomersPerDay).IsEqual(15);
    }

    [TestCase]
    public static void ShippedLotsFileHoldsTheSideWingLot()
    {
        var catalog = GD.Load<ExpansionLotCatalog>(ShippedLotsPath);

        AssertThat(catalog).IsNotNull();
        AssertThat(catalog!.Lots.Length).IsEqual(1);
        AssertThat(catalog.Lots[0].Id).IsEqual("side_wing_1");
        AssertThat(catalog.Lots[0].Price).IsEqual(1500);
    }

}
