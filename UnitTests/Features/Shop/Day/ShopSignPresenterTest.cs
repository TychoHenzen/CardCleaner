using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Shop.Day;

namespace CardCleaner.Tests.Features.Shop.Day;

[TestSuite]
public class ShopSignPresenterTest
{
    [TestCase]
    public static void TheBoardAndThePromptFollowTheDay()
    {
        var day = ShopDayTest.NewDay(500);
        var sign = new ShopSignPresenter { DayService = day };
        var changes = 0;
        sign.Changed += () => changes++;

        AssertBool(sign.IsOpen).IsFalse();
        AssertThat(sign.Face.Board).IsEqual("CLOSED");
        AssertThat(sign.Face.Prompt).IsEqual("Open the shop");

        day.OpenShop();
        AssertThat(changes).IsEqual(1);
        AssertBool(sign.IsOpen).IsTrue();
        AssertThat(sign.Face.Board).IsEqual("OPEN");
        AssertThat(sign.Face.Colour).IsEqual(ShopSignFace.Open.Colour);
        AssertThat(sign.Face.Prompt).IsEqual("Close the shop");

        day.CloseShop();
        AssertThat(changes).IsEqual(2);
        AssertThat(sign.Face.Board).IsEqual("CLOSED");
        AssertThat(sign.Face.Colour).IsEqual(ShopSignFace.Closed.Colour);

        day.Restore(3, 0);
        AssertThat(changes).IsEqual(3);
    }

    [TestCase]
    public static void TheClockNeverRepaintsTheSign()
    {
        var day = ShopDayTest.NewDay(500);
        var sign = new ShopSignPresenter { DayService = day };
        day.OpenShop();
        var changes = 0;
        sign.Changed += () => changes++;

        day.Tick(30);

        AssertThat(changes).IsEqual(0);
    }

    [TestCase]
    public static void InteractOpensThenClosesTheShop()
    {
        var day = ShopDayTest.NewDay(500);
        var sign = new ShopSignPresenter { DayService = day };

        sign.Interact();
        AssertBool(day.IsOpen).IsTrue();

        sign.Interact();
        AssertBool(day.IsOpen).IsFalse();
        AssertThat(day.Day).IsEqual(2);
    }

    [TestCase]
    public static void WithoutADayTheSignReadsClosedAndAClickDoesNothing()
    {
        var sign = new ShopSignPresenter();

        sign.Interact();

        AssertBool(sign.IsOpen).IsFalse();
        AssertThat(sign.Face.Board).IsEqual("CLOSED");
    }

    [TestCase]
    public static void DetachedStopsListeningAndAttachListensAgain()
    {
        var day = ShopDayTest.NewDay(500);
        var sign = new ShopSignPresenter { DayService = day };
        var changes = 0;
        sign.Changed += () => changes++;

        sign.Detach();
        day.OpenShop();
        AssertThat(changes).IsEqual(0);

        sign.Attach();
        day.CloseShop();
        AssertThat(changes).IsEqual(1);
    }

    [TestCase]
    public static void ResolveTakesTheDay()
    {
        var day = ShopDayTest.NewDay(500);
        var services = new ServiceHost();
        services.Container.RegisterSingleton<IShopDayService>(day);
        var sign = new ShopSignPresenter();

        sign.Resolve(services);

        AssertBool(ReferenceEquals(sign.DayService, day)).IsTrue();
    }
}
