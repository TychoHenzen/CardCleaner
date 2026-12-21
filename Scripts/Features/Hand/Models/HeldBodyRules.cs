using Godot;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     The numbers and choices of a body leaving the hand: where an item out of an open box may be set down, the
///     collision a body gets back, and whether a card released last frame still falls.
/// </summary>
public static class HeldBodyRules
{
    // How far away, and how level, the spot an item out of an open box is set down on may be: arm's reach, and a
    // surface no steeper than about 45 degrees. The item is set down a little above the spot and falls onto it.
    private const float PutOneDownReach = 4.5f;
    private const float LevelEnough = 0.7f;
    private const float PutDownLift = 0.05f;

    /// <summary>Where the ray that looks for a spot ends: arm's reach along the view from the eye.</summary>
    public static Vector3 PutDownRayEnd(Transform3D eye) => eye.Origin - eye.Basis.Z * PutOneDownReach;

    /// <summary>
    ///     Where an item out of an open box goes down on the surface the eye looks at, turned to the player's heading
    ///     (<paramref name="yaw" />) so it lies square to the view; null when the surface is too steep.
    /// </summary>
    public static Transform3D? PutDownSpot(Vector3 position, Vector3 normal, float yaw) =>
        normal.Y < LevelEnough
            ? null
            : new Transform3D(new Basis(Vector3.Up, yaw), position + Vector3.Up * PutDownLift);

    /// <summary>
    ///     The layer and mask a container or pile gets back: the ones it had, else the world layer alone.
    /// </summary>
    public static (uint Layer, uint Mask) CollisionBack(bool saved, (uint Layer, uint Mask) collision) =>
        saved ? collision : (1u, 1u);

    /// <summary>
    ///     Whether a card let go of last frame still falls: not freed, and not taken back into the hand (or locked into
    ///     a slot) in the same frame, which makes it belong to that holder now.
    /// </summary>
    public static bool StillFalls(bool alive, bool underWorld) => alive && underWorld;
}
