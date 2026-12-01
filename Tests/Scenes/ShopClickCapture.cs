using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Tests.TestUtilities;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Registers a substitute input service and hands the test the left click and right press callbacks a shop scene
/// registers, so the test can press them the way the device would.
/// </summary>
public static class ShopClickCapture
{
    /// <summary>
    /// Registers the substitute and captures the two callbacks. Returns the substitute, so a test can capture more
    /// callbacks on it.
    /// </summary>
    public static IInputService Register(
        Action<Action<MouseActionArgs>> onLeftClick, Action<Action<MouseActionArgs>> onRightPress)
    {
        var input = Substitute.For<IInputService>();
        TestServices.Container.RegisterSingleton(input);
        input.When(x => x.RegisterAction(Arg.Any<object>(), "interact", MouseButton.Left,
                Arg.Any<Action<MouseActionArgs>>()))
            .Do(ci => onLeftClick(ci.Arg<Action<MouseActionArgs>>()));
        input.When(x => x.RegisterAction(Arg.Any<object>(), "card_drop_prepare", MouseButton.Right,
                Arg.Any<Action<MouseActionArgs>>()))
            .Do(ci => onRightPress(ci.Arg<Action<MouseActionArgs>>()));
        return input;
    }
}
