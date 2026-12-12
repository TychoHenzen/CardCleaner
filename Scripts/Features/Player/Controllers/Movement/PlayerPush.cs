using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Controllers;

/// <summary>
///     Lets the player shove along what gives way (<see cref="IPushable" />, a card pile). Sliding against such a body
///     is no push, and the player's rounded feet ride up a low mound as up a ramp and walk over it, so the walk is
///     swept ahead of <c>MoveAndSlide</c>: a body that gives way is pushed, and for that step the player meets it as a
///     wall (<see cref="WallStepFloorAngle" />) and walks at its pace, so they follow it as it moves rather than
///     slipping off its side.
/// </summary>
internal static class PlayerPush
{
    /// <summary>
    ///     The steepest slope, in radians, the player still counts as floor in a step that shoves something: little
    ///     more than level, so the body they push is a wall however gently its rim slopes.
    /// </summary>
    public const float WallStepFloorAngle = 0.1f;

    // How far short of the pushed body the player stops, beyond the engine's own safe margin (1 mm).
    private const float Clearance = 0.005f;

    /// <summary>
    ///     Pushes the body that gives way ahead of <paramref name="player" /> walking at
    ///     <paramref name="velocity" /> for <paramref name="delta" /> seconds, if there is one. Returns true when
    ///     there was: the step is then taken with the body as a wall, and <paramref name="velocity" /> is slowed to the
    ///     pace the body moves at, and no further than the contact. <paramref name="probe" /> is the player's own collision record, kept for every step:
    ///     a new one each physics frame leaves a finalizable wrapper behind.
    /// </summary>
    public static bool Shove(CharacterBody3D player, ref Vector3 velocity, float delta, KinematicCollision3D probe)
    {
        var walking = new Vector3(velocity.X, 0f, velocity.Z);
        if (walking.IsZeroApprox() || delta <= 0f
                                   || !player.TestMove(player.GlobalTransform, walking * delta, probe)
                                   || probe.GetCollider() is not IPushable pushable)
            return false;

        var pace = pushable.PushedBy(walking, probe.GetNormal());
        if (pace <= 0f)
            return false;

        // No further than the contact less a hair, so no step is left over to slide along the body's round rim and
        // the engine never has to push the player out of it: a player who pushes a little off its middle would slip
        // round it. They stop just short, it moves on, and they follow.
        var room = Math.Max(0f, probe.GetTravel().Length() - Clearance);
        var slowed = walking.Normalized() * Math.Min(pace, room / delta);
        velocity = new Vector3(slowed.X, velocity.Y, slowed.Z);
        return true;
    }
}
