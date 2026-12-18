using Godot;

namespace CardCleaner.Scripts.Features.Pause.Models;

/// <summary>The cursor owner's mode: visible while any owner holds a claim, captured otherwise.</summary>
public static class CursorModes
{
    public static Input.MouseModeEnum For(bool hasClaims) =>
        hasClaims ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
}
