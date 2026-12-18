using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>Where an interactable button's mesh moves when it is pressed.</summary>
internal static class ButtonRules
{
    /// <summary>The position of the button mesh when it is pressed down.</summary>
    internal static Vector3 PressedPosition(Vector3 restingPosition, float pressDepth) =>
        restingPosition + Vector3.Down * pressDepth;
}
