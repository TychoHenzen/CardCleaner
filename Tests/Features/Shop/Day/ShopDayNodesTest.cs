using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Customers;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Tests.Scenes;
using CardCleaner.Tests.TestUtilities;
using Godot;
using Saveable;

namespace CardCleaner.Tests.Features.Shop.Day;

/// <summary>
///     What only the nodes do: build the plain shop day and money from their exports, register them for the scene,
///     resolve their services when injected, stop with a paused tree, and save through the tree. The rules of the
///     day and the money are unit suites (UnitTests/Features/Shop/Day).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopDayNodesTest
{
    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public static void ExportsBuildTheModels()
    {
        var day = AutoFree(new ShopDayService { OpeningMinutes = 600, ClosingMinutes = 660, DayLengthSeconds = 60 })!;
        var money = AutoFree(new MoneyService { StartingBalance = 120 })!;

        day.Model.OpenShop();
        day.Model.Tick(30);

        AssertThat(day.Model.OpeningMinute).IsEqual(600);
        AssertThat(day.Model.ClosingMinute).IsEqual(660);
        AssertThat(day.Model.MinutesOfDay).IsEqual(630);
        AssertThat(money.Model.Balance).IsEqual(120);
    }

    [TestCase]
    public static void ProvidersRegisterTheirModels()
    {
        var day = AutoFree(new ShopDayService())!;
        var money = AutoFree(new MoneyService())!;
        var container = new ServiceContainer();

        day.RegisterServices(container);
        money.RegisterServices(container);

        AssertObject(container.Resolve<IShopDayService>()).IsSame(day.Model);
        AssertObject(container.Resolve<IComplaintLog>()).IsSame(day.Model);
        AssertObject(container.Resolve<IMoneyService>()).IsSame(money.Model);
    }

    [TestCase]
    public static void ProvidersJoinTheGroupTheRootReads()
    {
        var root = new Node();
        var day = new ShopDayService();
        var money = new MoneyService();
        root.AddChild(day);
        root.AddChild(money);
        AddNode(root);

        AssertBool(day.IsInGroup("service_providers")).IsTrue();
        AssertBool(money.IsInGroup("service_providers")).IsTrue();
    }

    [TestCase]
    public static void InjectedDayResolvesMoneyBillsAndSave()
    {
        var money = new MoneyAccount(500);
        var bills = new DailyBillBook(new IDailyBillSource[] { new RentBillSource() });
        var save = new NoOpSaveGame();
        TestServices.Container.RegisterSingleton<IMoneyService>(money);
        TestServices.Container.RegisterSingleton<IDailyBillBook>(bills);
        TestServices.Container.RegisterSingleton<ISaveGameCommand>(save);
        var day = TestServices.Inject(new ShopDayService());

        AddNode(day);
        TestServices.ExecutePendingCallbacks();

        AssertObject(day.Model.Money).IsSame(money);
        AssertObject(day.Model.Bills).IsSame(bills);
        AssertObject(day.Model.SaveCommand).IsSame(save);
    }

    [TestCase]
    public static void ClockDoesNotAdvanceWhilePaused()
    {
        var day = new ShopDayService();
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.Root.AddChild(day);
        try
        {
            day.Model.OpenShop();
            tree.Paused = true;

            AssertThat(day.CanProcess()).IsFalse();
        }
        finally
        {
            tree.Paused = false;
            day.QueueFree();
        }
    }

    [TestCase]
    public static void TreeJsonRoundTrip()
    {
        var (firstRoot, firstDay, firstMoney) = NewTree(10);
        firstDay.Model.OpenShop();
        firstDay.Model.CloseShop();
        firstDay.Model.OpenShop();
        firstDay.Model.CloseShop();
        firstMoney.Model.Add(55);
        var json = SaveSystem.SerializeTree(firstRoot);

        var (secondRoot, secondDay, secondMoney) = NewTree(10);
        SaveSystem.LoadTreeFromJson(json, secondRoot);

        AssertThat(secondDay.Model.Day).IsEqual(firstDay.Model.Day);
        AssertThat(secondDay.Model.Debt).IsEqual(firstDay.Model.Debt);
        AssertThat(secondMoney.Model.Balance).IsEqual(firstMoney.Model.Balance);
        AssertThat(secondDay.Model.Day).IsEqual(3);
        AssertThat(secondMoney.Model.Balance).IsEqual(55);
    }

    private static DayTree NewTree(int startingBalance)
    {
        var root = AutoFree(new Node())!;
        var money = new MoneyService { StartingBalance = startingBalance };
        var day = new ShopDayService();
        day.Model.Money = money.Model;
        day.Model.Bills = new DailyBillBook(new IDailyBillSource[] { new RentBillSource() });
        root.AddChild(money);
        root.AddChild(day);
        return new DayTree(root, day, money);
    }

    // A saved tree: the day and money nodes under one root, as SaveSystem walks them.
    private sealed record DayTree(Node Root, ShopDayService Day, MoneyService Money);
}
