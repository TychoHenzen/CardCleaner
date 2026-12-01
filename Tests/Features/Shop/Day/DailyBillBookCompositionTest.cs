using System.Collections.Generic;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Expansion;
using CardCleaner.Scripts.Features.Shop.Staff;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Shop.Day;

/// <summary>
///     The bill book the game's [Service] scan builds: which bill sources it finds. The book's own sums are unit tests
///     (UnitTests DailyBillBookTest); the scan runs here because it reaches the composition root, a node.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class DailyBillBookCompositionTest
{
    private const int RentAmount = 40;

    [TestCase]
    public static void ScanBuildsTheBookWithRent()
    {
        var container = new ServiceContainer();
        var expansion = new NoLotsExpansion();
        container.RegisterSingleton(typeof(IShopExpansion), expansion);
        container.RegisterSingleton(typeof(IStaffService), new FakeStaffService());
        TestServices.RegisterGameServiceClasses(container);

        var book = container.Resolve<IDailyBillBook>();

        var lines = book.LinesFor(1);
        AssertThat(lines.Count).IsEqual(1);
        AssertThat(lines[0].Name).IsEqual("Rent");
        AssertThat(lines[0].Amount).IsEqual(RentAmount);
        AssertThat(book.TotalFor(1)).IsEqual(RentAmount);
        AssertThat(expansion.BuyRequests.Count).IsEqual(0);
    }

    [TestCase]
    public static void ScanBuildsTheBookWithTheCashierWage()
    {
        var container = new ServiceContainer();
        container.RegisterSingleton(typeof(IShopExpansion), new NoLotsExpansion());
        var staff = new FakeStaffService(StaffDefaults.Cashier());
        staff.HiredIds.Add(StaffDefaults.CashierId);
        container.RegisterSingleton(typeof(IStaffService), staff);
        TestServices.RegisterGameServiceClasses(container);

        var book = container.Resolve<IDailyBillBook>();

        var lines = book.LinesFor(1);
        AssertThat(lines.Count).IsEqual(2);
        AssertThat(lines[0].Name).IsEqual("Rent");
        AssertThat(lines[1].Name).IsEqual("Cashier wage");
        AssertThat(lines[1].Amount).IsEqual(StaffDefaults.CashierDailyWage);
        AssertThat(book.TotalFor(1)).IsEqual(RentAmount + StaffDefaults.CashierDailyWage);
    }

    private sealed class NoLotsExpansion : IShopExpansion
    {
        public ExpansionPlan Plan { get; } = new([], new HashSet<string>());

        public event System.Action<string>? Opened
        {
            add { }
            remove { }
        }

        public int ExtraCustomersPerDay => 0;

        public List<string> BuyRequests { get; } = new();

        public PurchaseOutcome TryBuy(string lotId)
        {
            BuyRequests.Add(lotId);
            return PurchaseOutcome.Unknown;
        }
    }
}
