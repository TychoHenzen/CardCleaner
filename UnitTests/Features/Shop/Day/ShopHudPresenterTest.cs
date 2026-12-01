using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopHudPresenterTest
{
    [TestCase]
    public static void LinesFollowTheDayTheClockAndTheMoney()
    {
        var day = ShopDayTest.NewDay(500);
        var hud = new ShopHudPresenter { DayService = day, Money = day.Money };
        var changes = 0;
        hud.Changed += () => changes++;

        AssertThat(hud.MoneyText).IsEqual("Money: 500");
        AssertThat(hud.DayText).IsEqual("Day 1");
        AssertThat(hud.TimeText).IsEqual("08:00");

        day.OpenShop(); // Opened, then the time
        day.Money!.Add(25);
        day.Tick(15);

        AssertThat(changes).IsEqual(4);
        AssertThat(hud.MoneyText).IsEqual("Money: 525");
        AssertThat(hud.TimeText).IsEqual("08:15");
    }

    [TestCase]
    public static void ClosingShowsTheNextDayAndThePaidBalance()
    {
        var day = ShopDayTest.NewDay(500);
        var hud = new ShopHudPresenter { DayService = day, Money = day.Money };
        day.OpenShop();
        var changes = 0;
        hud.Changed += () => changes++;

        day.CloseShop();

        AssertThat(changes).IsGreater(0);
        AssertThat(hud.DayText).IsEqual("Day 2");
        AssertThat(hud.MoneyText).IsEqual($"Money: {500 - RentBillSource.DefaultRentPerDay}");
        AssertThat(hud.TimeText).IsEqual("08:00");
    }

    [TestCase]
    public static void UnknownServicesReadAsDashes()
    {
        var hud = new ShopHudPresenter();

        AssertThat(hud.MoneyText).IsEqual("Money: -");
        AssertThat(hud.DayText).IsEqual("Day -");
        AssertThat(hud.TimeText).IsEqual("--:--");
    }

    [TestCase]
    public static void AssigningAServiceRaisesChanged()
    {
        var hud = new ShopHudPresenter();
        var changes = 0;
        hud.Changed += () => changes++;

        hud.DayService = ShopDayTest.NewDay(500);
        hud.Money = new MoneyAccount(10);

        AssertThat(changes).IsEqual(2);
        AssertThat(hud.MoneyText).IsEqual("Money: 10");
    }

    [TestCase]
    public static void AReplacedServiceIsNoLongerFollowed()
    {
        var first = new MoneyAccount(100);
        var second = new MoneyAccount(200);
        var hud = new ShopHudPresenter { Money = first };
        hud.Money = second;
        var changes = 0;
        hud.Changed += () => changes++;

        first.Add(5);
        AssertThat(changes).IsEqual(0);

        second.Add(5);
        AssertThat(changes).IsEqual(1);
        AssertThat(hud.MoneyText).IsEqual("Money: 205");
    }

    [TestCase]
    public static void DetachedStopsListeningAndAttachListensAgain()
    {
        var money = new MoneyAccount(100);
        var day = ShopDayTest.NewDay(500);
        var hud = new ShopHudPresenter { Money = money };
        var changes = 0;
        hud.Changed += () => changes++;

        hud.Detach();
        hud.DayService = day; // a service assigned while detached is not listened to either
        changes = 0;
        money.Add(5);
        day.OpenShop();
        AssertThat(changes).IsEqual(0);

        hud.Attach();
        money.Add(5);
        day.Tick(1);
        AssertThat(changes).IsEqual(2);
    }

    [TestCase]
    public static void ResolveFillsOnlyWhatIsNotAssigned()
    {
        var day = ShopDayTest.NewDay(500);
        var assigned = new MoneyAccount(7);
        var services = new ServiceHost();
        services.Container.RegisterSingleton<IShopDayService>(day);
        services.Container.RegisterSingleton<IMoneyService>(day.Money!);
        var hud = new ShopHudPresenter { Money = assigned };

        hud.Resolve(services);

        AssertBool(ReferenceEquals(hud.DayService, day)).IsTrue();
        AssertBool(ReferenceEquals(hud.Money, assigned)).IsTrue();
    }
}
