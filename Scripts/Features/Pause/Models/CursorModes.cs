using Godot;

namespace CardCleaner.Scripts.Features.Pause.Models;

/// <summary>What the cursor owner applies: the pointer shows while any owner holds a claim, and is captured otherwise.</summary>
public static class CursorModes
{
    public static Input.MouseModeEnum For(bool hasClaims) =>
        hasClaims ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
}
