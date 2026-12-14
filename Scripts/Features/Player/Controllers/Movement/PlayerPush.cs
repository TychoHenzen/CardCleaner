using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Controllers;

/// <summary>
///     Lets the player shove along what gives way (<see cref="IPushable" />, a card pile). Their rounded feet ride up a
///     low mound as up a ramp, so the walk is swept ahead of <c>MoveAndSlide</c> and a pushed body is met as a wall.
/// </summary>
internal sealed class PlayerPush : IDisposable
{
    // The steepest slope, in radians, the player counts as floor in a step that shoves something: little more than
    // level, so the body they push is a wall however gently its rim slopes.
    private const float WallStepFloorAngle = 0.1f;

    // How far short of the pushed body the player stops, beyond the engine's own safe margin (1 mm).
    private const float Clearance = 0.005f;

    private readonly CharacterBody3D _player;
    private readonly float _floorMaxAngle;

    // One record for every step: a new one each physics frame leaves a finalizable wrapper behind.
    private readonly KinematicCollision3D _probe = new();

    public PlayerPush(CharacterBody3D player)
    {
        _player = player;
        _floorMaxAngle = player.FloorMaxAngle;
    }

    /// <summary>
    ///     The velocity the player walks at for the next <paramref name="delta" /> seconds: the one asked for, or, when
    ///     a body that gives way stands in the path, slowed to the pace it moves at (and no further than a hair short
    ///     of it, so no step is left to slide along its round rim and the player never slips round it). That step is
    ///     taken with the body as a wall, so the player does not ride up its slope.
    /// </summary>
    public Vector3 Walk(Vector3 velocity, float delta)
    {
        var walking = new Vector3(velocity.X, 0f, velocity.Z);
        var pace = PaceAhead(walking, delta);
        _player.FloorMaxAngle = pace > 0f ? WallStepFloorAngle : _floorMaxAngle;
        if (pace <= 0f)
            return velocity;

        var room = Math.Max(0f, _probe.GetTravel().Length() - Clearance);
        var slowed = walking.Normalized() * Math.Min(pace, room / delta);
        return new Vector3(slowed.X, velocity.Y, slowed.Z);
    }

    public void Dispose() => _probe.Dispose();

    // The pace of the body that gives way in the path of the walk, pushed along as it is asked; 0 when there is none.
    private float PaceAhead(Vector3 walking, float delta) =>
        !walking.IsZeroApprox() && delta > 0f && _player.TestMove(_player.GlobalTransform, walking * delta, _probe)
        && _probe.GetCollider() is IPushable pushable
            ? pushable.PushedBy(walking, _probe.GetNormal())
            : 0f;
}
