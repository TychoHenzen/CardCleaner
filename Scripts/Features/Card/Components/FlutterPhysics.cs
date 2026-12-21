using System;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The air a falling card moves through: drag against its motion, lift across its face, and two flutters (a twist
///     about its normal and a pitch about its wing axis) that keep it from falling straight. The card passes in its own
///     velocity, face normal, clock and noise and applies what comes back.
/// </summary>
public static class FlutterPhysics
{
    /// <summary>Below this speed (metres per second) the card is at rest in the air and feels nothing.</summary>
    public const float MinSpeed = 0.01f;

    /// <summary>The scatter of drag and lift: plus or minus 5%.</summary>
    public const float ForceNoise = 0.05f;

    /// <summary>The scatter of each flutter: plus or minus 20%.</summary>
    public const float FlutterNoise = 0.2f;

    /// <summary>The range of the starting phase of each flutter, in radians.</summary>
    public const float PhaseRange = 2f * MathF.PI;

    private const float TwistFrequency = 5f;
    private const float PitchFrequency = 4f;

    /// <summary>Whether a card moving at <paramref name="velocity" /> feels the air at all.</summary>
    public static bool IsMoving(Vector3 velocity) => velocity.Length() >= MinSpeed;

    /// <summary>
    ///     The forces on a card moving at <paramref name="velocity" /> with its face along
    ///     <paramref name="normal" />, <paramref name="seconds" /> into the game. The flutters follow a sine of the
    ///     clock from their own starting phases, the pitch at a slightly different frequency.
    /// </summary>
    public static FlutterForces Forces(Vector3 velocity, Vector3 normal, float seconds, float twistPhase,
        float flipPhase, FlutterCoefficients coefficients, FlutterNoise noise)
    {
        var speed = velocity.Length();
        var dynamicPressure = 0.5f * coefficients.AirDensity * speed * speed;

        // 1) Drag, against the motion.
        var drag = -velocity.Normalized() * (dynamicPressure * coefficients.DragCoeff) * (1 + noise.Drag);

        // 2) Lift, across the card: the wing axis is across both the normal and the motion.
        var side = normal.Cross(velocity).Normalized();
        var liftDirection = side.Cross(normal).Normalized();
        var lift = liftDirection * (dynamicPressure * coefficients.LiftCoeff) * (1 + noise.Lift);

        // 3a) Twist flutter around the normal.
        var twistAngle = MathF.Sin((seconds + twistPhase) * TwistFrequency);
        var twistTorque = normal * twistAngle * coefficients.FlutterTwist * speed * (1 + noise.Twist);

        // 3b) Pitch flutter around the side axis (width-wise).
        var flipAngle = MathF.Sin((seconds + flipPhase) * PitchFrequency);
        var pitchTorque = side * flipAngle * coefficients.FlutterPitch * speed * (1 + noise.Pitch);

        return new FlutterForces(drag, lift, twistTorque + pitchTorque);
    }
}
