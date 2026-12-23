using Godot;

namespace CardCleaner.Scripts.Features.Conveyor.Models;

/// <summary>How the belt moves a card: straight at the marker at the belt's speed, aimed slightly high.</summary>
public static class ConveyorDrive
{
    // Lifts the aim, so a card does not drag on the belt on the way.
    private const float Lift = 0.1f;

    public static Vector3 Velocity(Vector3 card, Vector3 marker, float speed) =>
        (marker - card + new Vector3(0f, Lift, 0f)).Normalized() * speed;
}
