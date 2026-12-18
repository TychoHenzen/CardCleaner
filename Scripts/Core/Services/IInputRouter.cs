using Godot;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>
///     The decisions of the input service with no engine in them: which registered actions an event reaches, what
///     each action's state is, and what the just-pressed and just-released flags say. The node feeds it the plain
///     values of each event.
/// </summary>
public interface IInputRouter : IInputService
{
    /// <summary>A mouse motion, with the relative movement of the pointer.</summary>
    void MouseMotion(Vector2 relative);

    /// <summary>A mouse button press or release, with whether Shift was held.</summary>
    void MouseButtonEvent(MouseButton button, bool pressed, bool shift);

    /// <summary>A key press or release. The node leaves out key repeats.</summary>
    void KeyEvent(Key key, bool pressed);

    /// <summary>One frame: stores the polled movement and clears the just-pressed and just-released flags.</summary>
    void Tick(Vector2 movement);
}
