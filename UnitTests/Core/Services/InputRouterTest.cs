using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using Godot;

namespace CardCleaner.Tests.Core.Services;

[TestSuite]
public class InputRouterTest
{
    private IInputRouter _router = null!;
    private bool _actionTriggered;
    private bool _mouseActionPressed;
    private int _actionCallCount;

    [BeforeTest]
    public void Setup()
    {
        _router = InputRouters.Create();
        _actionTriggered = false;
        _mouseActionPressed = false;
        _actionCallCount = 0;
    }

    [TestCase]
    public void RegisteringAKeyActionMapsItAndLeavesItReleased()
    {
        _router.RegisterAction(this, "test_action", Key.Space, () => _actionTriggered = true);

        Assertions.AssertThat(_router.GetKeyForAction("test_action")).IsEqual(Key.Space);
        Assertions.AssertBool(_router.IsActionPressed("test_action")).IsFalse();
    }

    [TestCase]
    public void RegisteringAMouseActionMapsTheButton()
    {
        _router.RegisterAction(this, "test_mouse", MouseButton.Left, _ => { });

        Assertions.AssertThat(_router.GetMouseButtonForAction("test_mouse")).IsEqual(MouseButton.Left);
    }

    [TestCase]
    public void UnregisteringAnActionClearsItsMapping()
    {
        _router.RegisterAction(this, "test_action", Key.Space, () => _actionTriggered = true);

        _router.UnregisterAction(this, "test_action");

        Assertions.AssertThat(_router.GetKeyForAction("test_action")).IsEqual(Key.Unknown);
        _router.KeyEvent(Key.Space, true);
        Assertions.AssertBool(_actionTriggered).IsFalse();
    }

    [TestCase]
    public void UnregisteringAnOwnersActionsLeavesAnotherOwnersAlone()
    {
        var other = new object();
        _router.RegisterAction(this, "action1", Key.Space, () => { });
        _router.RegisterAction(this, "action2", Key.Enter, () => { });
        _router.RegisterAction(other, "action3", Key.Tab, () => { });

        _router.UnregisterAllActions(this);

        Assertions.AssertThat(_router.GetKeyForAction("action1")).IsEqual(Key.Unknown);
        Assertions.AssertThat(_router.GetKeyForAction("action2")).IsEqual(Key.Unknown);
        Assertions.AssertThat(_router.GetKeyForAction("action3")).IsEqual(Key.Tab);
    }

    [TestCase]
    public void RemappingAKeyActionMovesItToTheNewKey()
    {
        _router.RegisterAction(this, "test_action", Key.Space, () => _actionCallCount++);

        _router.RemapAction("test_action", Key.Enter);
        _router.KeyEvent(Key.Space, true);
        _router.KeyEvent(Key.Enter, true);

        Assertions.AssertThat(_router.GetKeyForAction("test_action")).IsEqual(Key.Enter);
        Assertions.AssertThat(_router.GetMouseButtonForAction("test_action")).IsNull();
        Assertions.AssertThat(_actionCallCount).IsEqual(1);
    }

    [TestCase]
    public void RemappingAMouseActionMovesItToTheNewButton()
    {
        _router.RegisterAction(this, "test_action", MouseButton.Left, _ => { });

        _router.RemapAction("test_action", MouseButton.Right);

        Assertions.AssertThat(_router.GetMouseButtonForAction("test_action")).IsEqual(MouseButton.Right);
        Assertions.AssertThat(_router.GetKeyForAction("test_action")).IsEqual(Key.Unknown);
    }

    [TestCase]
    public void RemappingAnUnknownActionChangesNothing()
    {
        _router.RemapAction("missing", Key.Enter);

        Assertions.AssertThat(_router.GetKeyForAction("missing")).IsEqual(Key.Unknown);
    }

    [TestCase]
    public void AKeyPressRunsTheActionAndHoldsItPressedUntilRelease()
    {
        _router.RegisterAction(this, "test_action", Key.Space, () => _actionTriggered = true);

        _router.KeyEvent(Key.Space, true);

        Assertions.AssertBool(_actionTriggered).IsTrue();
        Assertions.AssertBool(_router.IsActionPressed("test_action")).IsTrue();

        _actionTriggered = false;
        _router.KeyEvent(Key.Space, false);

        Assertions.AssertBool(_actionTriggered).IsFalse(); // A release does not run the callback
        Assertions.AssertBool(_router.IsActionPressed("test_action")).IsFalse();
    }

    [TestCase]
    public void AMousePressAndReleaseBothReachTheAction()
    {
        _router.RegisterAction(this, "test_mouse", MouseButton.Left, args =>
        {
            _mouseActionPressed = args.Pressed;
            _actionCallCount++;
        });

        _router.MouseButtonEvent(MouseButton.Left, true, false);
        Assertions.AssertBool(_mouseActionPressed).IsTrue();

        _router.MouseButtonEvent(MouseButton.Left, false, false);
        Assertions.AssertBool(_mouseActionPressed).IsFalse();
        Assertions.AssertThat(_actionCallCount).IsEqual(2);
    }

    [TestCase]
    public void JustPressedAndJustReleasedLastOneTick()
    {
        _router.RegisterAction(this, "test_action", Key.Space, () => { });
        Assertions.AssertBool(_router.IsActionJustPressed("test_action")).IsFalse();
        Assertions.AssertBool(_router.IsActionJustReleased("test_action")).IsFalse();

        _router.KeyEvent(Key.Space, true);
        Assertions.AssertBool(_router.IsActionJustPressed("test_action")).IsTrue();
        Assertions.AssertBool(_router.IsActionJustReleased("test_action")).IsFalse();

        _router.Tick(Vector2.Zero);
        Assertions.AssertBool(_router.IsActionJustPressed("test_action")).IsFalse();

        _router.KeyEvent(Key.Space, false);
        Assertions.AssertBool(_router.IsActionJustReleased("test_action")).IsTrue();

        _router.Tick(Vector2.Zero);
        Assertions.AssertBool(_router.IsActionJustReleased("test_action")).IsFalse();
    }

    [TestCase]
    public void TickStoresTheMovement()
    {
        _router.Tick(new Vector2(1, -1));

        Assertions.AssertThat(_router.MovementInput).IsEqual(new Vector2(1, -1));
    }

    [TestCase]
    public void RawEventsAreRaised()
    {
        var motion = Vector2.Zero;
        var buttons = new List<(MouseButton, bool)>();
        var keys = new List<(Key, bool)>();
        _router.MouseMoved += delta => motion = delta;
        _router.MouseButtonChanged += (button, pressed) => buttons.Add((button, pressed));
        _router.KeyChanged += (key, pressed) => keys.Add((key, pressed));

        _router.MouseMotion(new Vector2(10, -5));
        _router.MouseButtonEvent(MouseButton.Right, true, false);
        _router.KeyEvent(Key.A, true);

        Assertions.AssertThat(motion).IsEqual(new Vector2(10, -5));
        Assertions.AssertThat(buttons.Count).IsEqual(1);
        Assertions.AssertThat(keys.Count).IsEqual(1);
    }

    [TestCase]
    public void SuspendedActionsIgnorePressesButStillGetMouseReleases()
    {
        _router.RegisterAction(this, "test_action", Key.Space, () => _actionCallCount++);
        var mouseCalls = 0;
        _router.RegisterAction(this, "test_mouse", MouseButton.Left, args =>
        {
            _mouseActionPressed = args.Pressed;
            mouseCalls++;
        });
        _router.MouseButtonEvent(MouseButton.Left, true, false);

        _router.ActionsSuspended = true;
        _router.KeyEvent(Key.Space, true);
        _router.MouseButtonEvent(MouseButton.Left, false, false);
        _router.MouseButtonEvent(MouseButton.Left, true, false);

        Assertions.AssertThat(_actionCallCount).IsEqual(0);
        Assertions.AssertBool(_router.IsActionPressed("test_action")).IsFalse();
        Assertions.AssertThat(mouseCalls).IsEqual(2);
        Assertions.AssertBool(_mouseActionPressed).IsFalse();

        _router.ActionsSuspended = false;
        _router.KeyEvent(Key.Space, true);

        Assertions.AssertThat(_actionCallCount).IsEqual(1);
    }

    // Godot sends one wheel step as a press and then a release, so a test sends both, never the press alone.
    [TestCase]
    public void AWheelStepUpAndDownEachReachTheirAction()
    {
        var calls = new List<(string Action, MouseActionArgs Args)>();
        _router.RegisterAction(this, "wheel_up", MouseButton.WheelUp, args => calls.Add(("wheel_up", args)));
        _router.RegisterAction(this, "wheel_down", MouseButton.WheelDown, args => calls.Add(("wheel_down", args)));

        WheelStep(MouseButton.WheelUp);
        WheelStep(MouseButton.WheelDown);

        Assertions.AssertThat(calls.Select(call => $"{call.Action}:{call.Args.Pressed}").ToArray())
            .IsEqual(new[] { "wheel_up:True", "wheel_up:False", "wheel_down:True", "wheel_down:False" });
        Assertions.AssertBool(_router.IsActionPressed("wheel_up")).IsFalse();
        Assertions.AssertBool(_router.IsActionPressed("wheel_down")).IsFalse();
    }

    [TestCase]
    public void AClickReportsWhetherShiftWasHeld()
    {
        var seen = new List<MouseActionArgs>();
        _router.RegisterAction(this, "test_mouse", MouseButton.Left, seen.Add);

        _router.MouseButtonEvent(MouseButton.Left, true, true);
        _router.MouseButtonEvent(MouseButton.Left, false, true);
        _router.MouseButtonEvent(MouseButton.Left, true, false);

        Assertions.AssertThat(seen.ToArray()).IsEqual(new[]
        {
            new MouseActionArgs(true, true),
            new MouseActionArgs(false, true),
            new MouseActionArgs(true, false)
        });
    }

    private void WheelStep(MouseButton wheel)
    {
        _router.MouseButtonEvent(wheel, true, false);
        _router.MouseButtonEvent(wheel, false, false);
    }
}
