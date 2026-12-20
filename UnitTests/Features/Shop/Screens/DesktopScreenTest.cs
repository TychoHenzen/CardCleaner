using CardCleaner.Scripts.Features.Shop.Screens;

namespace CardCleaner.Tests.Features.Shop.Screens;

[TestSuite]
public class DesktopScreenTest
{
    private static IDesktopScreen WithApps(params DesktopApp[] installed) => DesktopScreens.Create(installed);

    [TestCase]
    public void ADesktopStartsOnTheIconsWithNoWindow()
    {
        IDesktopScreen screen = WithApps(DesktopApp.Stock, DesktopApp.Bills);

        AssertThat(screen.WindowVisible).IsFalse();
        AssertThat(screen.IsShown(DesktopApp.Stock)).IsFalse();
    }

    [TestCase]
    public void OnlyAssignedAppsAreInstalled()
    {
        IDesktopScreen screen = WithApps(DesktopApp.Stock);

        AssertThat(screen.IsInstalled(DesktopApp.Stock)).IsTrue();
        AssertThat(screen.IsInstalled(DesktopApp.Staff)).IsFalse();
    }

    [TestCase]
    public void OpeningAnAppShowsItInTheWindow()
    {
        IDesktopScreen screen = WithApps(DesktopApp.Stock, DesktopApp.Bills);

        screen.Open(DesktopApp.Bills);

        AssertThat(screen.WindowVisible).IsTrue();
        AssertThat(screen.IsShown(DesktopApp.Bills)).IsTrue();
        AssertThat(screen.IsShown(DesktopApp.Stock)).IsFalse();
    }

    [TestCase]
    public void OpeningASecondAppHidesTheFirst()
    {
        IDesktopScreen screen = WithApps(DesktopApp.Stock, DesktopApp.Bills);
        screen.Open(DesktopApp.Stock);

        screen.Open(DesktopApp.Bills);

        AssertThat(screen.IsShown(DesktopApp.Stock)).IsFalse();
        AssertThat(screen.IsShown(DesktopApp.Bills)).IsTrue();
    }

    [TestCase]
    public void AnAppThatIsNotInstalledDoesNotOpen()
    {
        IDesktopScreen screen = WithApps(DesktopApp.Stock);

        screen.Open(DesktopApp.Staff);

        AssertThat(screen.WindowVisible).IsFalse();
        AssertThat(screen.IsShown(DesktopApp.Staff)).IsFalse();
    }

    [TestCase]
    public void ResettingReturnsToTheIcons()
    {
        IDesktopScreen screen = WithApps(DesktopApp.Stock);
        screen.Open(DesktopApp.Stock);

        screen.Reset();

        AssertThat(screen.WindowVisible).IsFalse();
        AssertThat(screen.IsShown(DesktopApp.Stock)).IsFalse();
    }

    [TestCase]
    public void EveryAppHasOneIconRow()
    {
        AssertThat(DesktopScreens.Icons.Count).IsEqual(System.Enum.GetValues<DesktopApp>().Length);
    }
}
