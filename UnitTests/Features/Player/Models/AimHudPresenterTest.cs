using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Pause.Models;
using CardCleaner.Scripts.Features.Player.Models;
using NSubstitute;

namespace CardCleaner.Tests.Features.Player.Models;

/// <summary>The aim HUD's crosshair, click prompt and key hints, decided without the engine.</summary>
[TestSuite]
public class AimHudPresenterTest
{
    [TestCase]
    public static void AHudIsHiddenOnlyWhileSomethingElseHoldsTheCursor()
    {
        var hud = new object();
        var cursor = Substitute.For<ICursorOwner>();
        var presenter = AimHudPresenters.Create();
        AssertThat(presenter.IsShownTo(hud)).IsTrue();

        presenter.UseCursor(cursor);
        AssertThat(presenter.IsShownTo(hud)).IsTrue();
        cursor.HasClaimOtherThan(hud).Returns(true);

        AssertThat(presenter.IsShownTo(hud)).IsFalse();
    }

    [TestCase]
    public static void TheCrosshairIsRedrawnOnlyWhenSomethingComesOrGoesUnderIt()
    {
        var presenter = AimHudPresenters.Create();

        AssertThat(presenter.Aim(false)).IsFalse();
        AssertThat(presenter.Aim(true)).IsTrue();
        AssertThat(presenter.Aim(true)).IsFalse();
        AssertThat(presenter.HasTarget).IsTrue();
        AssertThat(presenter.Aim(false)).IsTrue();
        AssertThat(presenter.HasTarget).IsFalse();
    }

    [TestCase]
    public static void TheHintRowFollowsTheBoardWhileTheHudIsAttached()
    {
        var board = new ControlHintBoard();
        var presenter = AimHudPresenters.Create();
        var redraws = 0;
        presenter.HintsChanged += () => redraws++;
        AssertThat(presenter.Hints.Count).IsEqual(0);

        presenter.UseHints(board);
        board.Publish(presenter, [new ControlHint("Q", "Open the pack")]);
        AssertThat(redraws).IsEqual(2);
        AssertThat(presenter.Hints.Count).IsEqual(1);

        presenter.Detach();
        board.Clear(presenter);
        AssertThat(redraws).IsEqual(2);

        presenter.Attach();
        AssertThat(redraws).IsEqual(3);
        AssertThat(presenter.Hints.Count).IsEqual(0);
    }

    [TestCase]
    public static void TheHudNamesTheClickKeyAndWritesEachHintAsKeyAndAction()
    {
        AssertThat(AimHudSheet.ClickKey).IsEqual("LMB");
        AssertThat(AimHudSheet.HintLine(new ControlHint("RMB", "Put it down"))).IsEqual("RMB: Put it down");
        AssertThat(AimHudSheet.ShowsPrompt(string.Empty)).IsFalse();
        AssertThat(AimHudSheet.ShowsPrompt("Use")).IsTrue();
    }
}
