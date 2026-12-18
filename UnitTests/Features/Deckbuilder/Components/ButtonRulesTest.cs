using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>Where an interactable button's mesh dips to when it is pressed.</summary>
[TestSuite]
public class ButtonRulesTest
{
    [TestCase]
    public static void APressedButtonSitsOneDepthBelowItsRestingPosition()
    {
        var pressed = ButtonRules.PressedPosition(new Vector3(1, 2, 3), 0.25f);

        AssertThat(pressed).IsEqual(new Vector3(1, 1.75f, 3));
    }
}
