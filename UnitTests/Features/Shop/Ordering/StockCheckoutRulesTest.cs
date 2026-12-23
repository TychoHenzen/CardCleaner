using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Tests.Features.Shop.Ordering;

[TestSuite]
public class StockCheckoutRulesTest
{
    private const int ShopLevel = 2;
    private const string DeliveredMessage = "Ordered. Items are at the delivery point.";

    private static readonly StockEntry Cheap = new("cheap", "Cheap", 40, 1);
    private static readonly StockEntry Dear = new("dear", "Dear", 90, 1);
    private static readonly StockEntry Locked = new("locked", "Locked", 60, 4);

    /// <summary>An ordering that records each id asked for and delivers the first <c>limit</c> of them.</summary>
    private sealed class Orders(int limit = int.MaxValue, OrderStatus failure = OrderStatus.DeliveryFull)
    {
        public List<string> Calls { get; } = [];

        public OrderStatus? Order(string id)
        {
            Calls.Add(id);
            return id == "unknown" ? null : Calls.Count <= limit ? OrderStatus.Success : failure;
        }
    }

    private static OrderCart CartOf(params StockEntry[] entries)
    {
        var cart = new OrderCart();
        foreach (var entry in entries)
            cart.TryAdd(entry, 5);
        return cart;
    }

    [TestCase]
    public static void CheckoutDeliversEveryUnitAndEmptiesTheCart()
    {
        var cart = CartOf(Cheap, Cheap);
        var orders = new Orders();

        var message = StockCheckoutRules.Run(cart, 150, ShopLevel, orders.Order);

        AssertThat(message).IsEqual(DeliveredMessage);
        AssertThat(string.Join(",", orders.Calls)).IsEqual("cheap,cheap");
        AssertBool(cart.IsEmpty).IsTrue();
    }

    [TestCase]
    public static void ATotalAboveTheBalanceOrdersNothingAndKeepsTheCart()
    {
        var cart = CartOf(Dear, Dear);
        var orders = new Orders();

        var message = StockCheckoutRules.Run(cart, 150, ShopLevel, orders.Order);

        AssertThat(message).IsEqual("Not enough money. You are 30 short.");
        AssertThat(orders.Calls.Count).IsEqual(0);
        AssertThat(cart.Quantity("dear")).IsEqual(2);
    }

    [TestCase]
    public static void ALineLockedAtCheckoutIsRefusedByNameAndNothingIsOrdered()
    {
        var cart = CartOf(Locked);
        var orders = new Orders();

        var message = StockCheckoutRules.Run(cart, 150, ShopLevel, orders.Order);

        AssertThat(message).IsEqual("Locked is locked. Reach a higher shop level to order it.");
        AssertThat(orders.Calls.Count).IsEqual(0);
    }

    [TestCase]
    public static void AnEmptyCartIsRefusedAndStaysUsable()
    {
        var cart = new OrderCart();
        var orders = new Orders();

        var message = StockCheckoutRules.Run(cart, 150, ShopLevel, orders.Order);

        AssertThat(message).IsEqual("Your cart is empty.");
        AssertThat(orders.Calls.Count).IsEqual(0);
        AssertBool(cart.TryAdd(Cheap, ShopLevel)).IsTrue();
    }

    [TestCase]
    public static void ASecondPressAfterSuccessFindsTheCartEmpty()
    {
        var cart = CartOf(Cheap);
        var orders = new Orders();
        StockCheckoutRules.Run(cart, 150, ShopLevel, orders.Order);

        var message = StockCheckoutRules.Run(cart, 110, ShopLevel, orders.Order);

        AssertThat(message).IsEqual("Your cart is empty.");
        AssertThat(orders.Calls.Count).IsEqual(1);
    }

    [TestCase]
    public static void ADeliveryThatStopsMidRunKeepsWhatWasDeliveredAndLeavesTheRest()
    {
        var cart = CartOf(Cheap, Cheap);
        var orders = new Orders(limit: 1);

        var message = StockCheckoutRules.Run(cart, 150, ShopLevel, orders.Order);

        AssertThat(message).IsEqual(
            "Delivered 1 of 2. The delivery area is full. Move delivered items off it first.");
        AssertThat(orders.Calls.Count).IsEqual(2);
        AssertThat(cart.Quantity("cheap")).IsEqual(1);
        AssertThat(cart.Total).IsEqual(40);
    }

    [TestCase]
    public static void ARetryAfterAPartialRunOrdersOnlyTheUnitsThatRemain()
    {
        var cart = CartOf(Cheap, Cheap);
        StockCheckoutRules.Run(cart, 150, ShopLevel, new Orders(limit: 1).Order);
        var retry = new Orders();

        var message = StockCheckoutRules.Run(cart, 110, ShopLevel, retry.Order);

        AssertThat(message).IsEqual(DeliveredMessage);
        AssertThat(string.Join(",", retry.Calls)).IsEqual("cheap");
        AssertBool(cart.IsEmpty).IsTrue();
    }

    [TestCase]
    public static void AnItemTheCatalogDoesNotSellStopsTheRunAsInvalid()
    {
        var cart = CartOf(new StockEntry("unknown", "Unknown", 10, 1));

        var message = StockCheckoutRules.Run(cart, 150, ShopLevel, new Orders().Order);

        AssertThat(message).IsEqual("Delivered 0 of 1. That item is not sold here.");
        AssertThat(cart.Quantity("unknown")).IsEqual(1);
    }

    [TestCase]
    public static void WithoutAMoneyOrOrderingServiceCheckoutIsUnavailable()
    {
        var cart = CartOf(Cheap);
        var orders = new Orders();

        AssertThat(StockCheckoutRules.Run(cart, null, ShopLevel, orders.Order))
            .IsEqual("Ordering is unavailable right now.");
        AssertThat(StockCheckoutRules.Run(cart, 150, ShopLevel, null)).IsEqual("Ordering is unavailable right now.");
        AssertThat(orders.Calls.Count).IsEqual(0);
        AssertThat(cart.Quantity("cheap")).IsEqual(1);
    }
}
