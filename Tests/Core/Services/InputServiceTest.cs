using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using Godot;

namespace CardCleaner.Tests.Core.Services;

/// <summary>The node's wiring: engine input events reach the router. The rules are in InputRouterTest.</summary>
[TestSuite]
[RequireGodotRuntime]
public class InputServiceTest
{
    private InputService _service = null!;
    private int _actionCallCount;

    [BeforeTest]
    public void Setup()
    {
        _service = new InputService();
        Assertions.AddNode(_service);
        _actionCallCount = 0;
    }

    [TestCase]
    public void AKeyEventReachesItsRegisteredAction()
    {
        _service.RegisterAction(this, "test_action", Key.Space, () => _actionCallCount++);

        _service._Input(new InputEventKey { Keycode = Key.Space, Pressed = true, Echo = false });

        Assertions.AssertThat(_actionCallCount).IsEqual(1);
        Assertions.AssertBool(_service.IsActionPressed("test_action")).IsTrue();
    }

    [TestCase]
    public void AKeyEchoIsIgnored()
    {
        _service.RegisterAction(this, "test_action", Key.Space, () => _actionCallCount++);

        _service._Input(new InputEventKey { Keycode = Key.Space, Pressed = true, Echo = false });
        _service._Input(new InputEventKey { Keycode = Key.Space, Pressed = true, Echo = true });

        Assertions.AssertThat(_actionCallCount).IsEqual(1);
    }

    [TestCase]
    public void AMouseClickCarriesTheShiftState()
    {
        MouseActionArgs? seen = null;
        _service.RegisterAction(this, "test_mouse", MouseButton.Left, args => seen = args);

        _service._Input(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = true, ShiftPressed = true
        });

        Assertions.AssertThat(seen).IsEqual(new MouseActionArgs(true, true));
    }

    [TestCase]
    public void AMouseMotionRaisesTheRelativeMovement()
    {
        var delta = Vector2.Zero;
        _service.MouseMoved += d => delta = d;

        _service._Input(new InputEventMouseMotion { Relative = new Vector2(10, -5) });

        Assertions.AssertThat(delta).IsEqual(new Vector2(10, -5));
    }

    [TestCase]
    public void AFrameClearsTheJustPressedFlag()
    {
        _service.RegisterAction(this, "test_action", Key.Space, () => { });
        _service._Input(new InputEventKey { Keycode = Key.Space, Pressed = true, Echo = false });
        Assertions.AssertBool(_service.IsActionJustPressed("test_action")).IsTrue();

        _service._Process(0.016);

        Assertions.AssertBool(_service.IsActionJustPressed("test_action")).IsFalse();
    }
}
