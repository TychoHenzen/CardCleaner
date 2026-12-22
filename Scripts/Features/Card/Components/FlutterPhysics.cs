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

        // 2) Lift, across the motion like a sheet of paper's: the part of the normal that is at right angles to the
        // velocity, pointed toward the side the air pushes the card (the lower edge of a falling card). Its strength
        // follows the sine of twice the angle between normal and velocity, so it is full at a 45 degree slant and
        // nothing when the card falls flat or on its edge. With c the cosine of that angle, that is -2c times the
        // normal's part across the velocity, which is also unchanged when the card is turned over.
        var side = normal.Cross(velocity).Normalized();
        var lift = SlantLift(velocity.Normalized(), normal.Normalized())
                   * (dynamicPressure * coefficients.LiftCoeff) * (1 + noise.Lift);

        // 3a) Twist flutter around the normal.
        var twistAngle = MathF.Sin((seconds + twistPhase) * TwistFrequency);
        var twistTorque = normal * twistAngle * coefficients.FlutterTwist * speed * (1 + noise.Twist);

        // 3b) Pitch flutter around the side axis (width-wise).
        var flipAngle = MathF.Sin((seconds + flipPhase) * PitchFrequency);
        var pitchTorque = side * flipAngle * coefficients.FlutterPitch * speed * (1 + noise.Pitch);

        return new FlutterForces(drag, lift, twistTorque + pitchTorque);
    }

    /// <summary>
    ///     The lift for a unit <paramref name="direction" /> of motion and unit face <paramref name="normal" />, as a
    ///     fraction of the full lift: at right angles to the motion, with the length of the sine of twice the angle
    ///     between them, and the same whichever side of the card faces up.
    /// </summary>
    private static Vector3 SlantLift(Vector3 direction, Vector3 normal)
    {
        var cosine = normal.Dot(direction);
        var across = normal - direction * cosine;
        return across * (-2f * cosine);
    }
}
