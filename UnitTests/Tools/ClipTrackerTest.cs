using System.Collections.Generic;
using HiddenDesktop;

namespace CardCleaner.Tests.Tools;

/// <summary>
///     The e2e launcher reports and releases only a cursor clip the hidden game set, which is a clip equal to the
///     client rectangle of one of the game's windows. A clip another program takes, changes or lets go is left alone.
/// </summary>
[TestSuite]
public class ClipTrackerTest
{
    // A rectangle as (left, top, right, bottom), compared by value.
    private static readonly (int, int, int, int) FullScreen = (0, 0, 1707, 1067);
    private static readonly (int, int, int, int) OtherAppsClip = (451, 293, 1304, 773);
    private static readonly (int, int, int, int) GameWindow = (100, 100, 740, 460);

    private static readonly IReadOnlyCollection<(int, int, int, int)> GameWindows = [GameWindow];

    [TestCase]
    public static void AnotherAppReleasingItsClipToTheFullScreenIsNotTheGames()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(OtherAppsClip);

        var set = tracker.Observe(FullScreen, () => GameWindows);

        AssertThat(set.HasValue).IsFalse();
    }

    [TestCase]
    public static void AnotherAppsClipIsNeverTheGamesHoweverOftenItChanges()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(FullScreen);
        var seen = new List<(int, int, int, int)?>
        {
            tracker.Observe(OtherAppsClip, () => GameWindows),
            tracker.Observe(FullScreen, () => GameWindows),
            tracker.Observe(OtherAppsClip, () => GameWindows),
            tracker.Observe(OtherAppsClip, () => GameWindows),
        };

        AssertThat(seen.TrueForAll(clip => !clip.HasValue)).IsTrue();
    }

    [TestCase]
    public static void ThePlayersOwnClipHeldAtLaunchIsNotAChange()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(OtherAppsClip);

        var set = tracker.Observe(OtherAppsClip, () => GameWindows);

        AssertThat(set.HasValue).IsFalse();
    }

    [TestCase]
    public static void AClipEqualToTheGamesClientRectangleIsTheGames()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(FullScreen);

        var set = tracker.Observe(GameWindow, () => GameWindows);

        AssertThat(set).IsEqual(GameWindow);
    }

    [TestCase]
    public static void TheGameTakingItsClipOverAnotherAppsIsTheGames()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(OtherAppsClip);

        var set = tracker.Observe(GameWindow, () => GameWindows);

        AssertThat(set).IsEqual(GameWindow);
    }

    [TestCase]
    public static void TheGameClippingAgainAfterTheLauncherReleasedItIsTheGamesAgain()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(FullScreen);
        tracker.Observe(GameWindow, () => GameWindows);
        tracker.Released(FullScreen);

        var again = tracker.Observe(GameWindow, () => GameWindows);

        AssertThat(again).IsEqual(GameWindow);
    }

    [TestCase]
    public static void AClipTheLauncherReleasedIsNotSeenAsAChange()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(FullScreen);
        tracker.Observe(GameWindow, () => GameWindows);
        tracker.Released(FullScreen);

        var after = tracker.Observe(FullScreen, () => GameWindows);

        AssertThat(after.HasValue).IsFalse();
    }

    [TestCase]
    public static void TheGamesWindowsAreOnlyReadWhenTheClipChanged()
    {
        var tracker = new ClipTracker<(int, int, int, int)>(OtherAppsClip);
        var reads = 0;
        IReadOnlyCollection<(int, int, int, int)> Windows()
        {
            reads++;
            return GameWindows;
        }

        tracker.Observe(OtherAppsClip, Windows);
        tracker.Observe(OtherAppsClip, Windows);
        tracker.Observe(FullScreen, Windows);

        AssertThat(reads).IsEqual(1);
    }
}
