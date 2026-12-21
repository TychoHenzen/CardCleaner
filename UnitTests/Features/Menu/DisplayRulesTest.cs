using CardCleaner.Scripts.Features.Menu.Models;
using Godot;

namespace CardCleaner.Tests.Features.Menu;

/// <summary>The window the options ask for.</summary>
[TestSuite]
public class DisplayRulesTest
{
    [TestCase]
    public void FullscreenHasNoSize()
    {
        var choice = DisplayRules.For(GameOptions.Defaults with { Fullscreen = true });

        AssertBool(choice.Fullscreen).IsTrue();
        AssertBool(choice.Size == null).IsTrue();
    }

    [TestCase]
    public void WindowedUsesTheResolutionAndVsync()
    {
        var choice = DisplayRules.For(GameOptions.Defaults with { ResolutionIndex = 2, Vsync = false });

        AssertBool(choice.Fullscreen).IsFalse();
        AssertBool(choice.Size == new Vector2I(1920, 1080)).IsTrue();
        AssertBool(choice.Vsync).IsFalse();
    }

    [TestCase]
    public void AnOutOfRangeIndexGivesTheNearestSize() =>
        AssertBool(DisplayRules.For(GameOptions.Defaults with { ResolutionIndex = 99 }).Size
                   == new Vector2I(2560, 1440)).IsTrue();

    [TestCase]
    public void EveryResolutionHasALabel() =>
        AssertThat(string.Join(" ", DisplayRules.ResolutionLabels))
            .IsEqual("1280x720 1600x900 1920x1080 2560x1440");
}
