using System;
using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     How hard and which way the player throws a carried pile: a heavy toss, along the view and a little above it,
///     whose speed falls as the pile grows heavier (the player's strength over the pile's mass, held between
///     <see cref="LeastSpeed" /> and <see cref="MostSpeed" />).
/// </summary>
public static class PileThrow
{
    /// <summary>The slowest a pile leaves the hand, in metres per second, however heavy it is.</summary>
    public const float LeastSpeed = 2f;

    /// <summary>The fastest a pile leaves the hand, in metres per second, however light it is.</summary>
    public const float MostSpeed = 8f;

    // The momentum the player gives a pile, in kilogram metres per second: a 150-card pile (7.5 kg) leaves at 5 m/s.
    private const float Strength = 37.5f;

    // How far above the view the toss aims, as a rise per metre ahead (about 11 degrees).
    private const float Lift = 0.2f;

    /// <summary>The speed a pile of <paramref name="count" /> cards leaves the hand at.</summary>
    public static float Speed(int count) =>
        Math.Clamp(Strength / CardBundleRules.MassOf(count), LeastSpeed, MostSpeed);

    /// <summary>
    ///     The velocity a pile of <paramref name="count" /> cards is thrown at when the view looks along
    ///     <paramref name="aim" />.
    /// </summary>
    public static Vector3 Velocity(Vector3 aim, int count) =>
        (aim.Normalized() + Vector3.Up * Lift).Normalized() * Speed(count);
}
