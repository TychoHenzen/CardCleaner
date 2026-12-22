using System;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The air a falling card moves through: drag against its motion, lift across its motion, and two flutters (a twist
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

        // 2) Lift, across the motion: the air pushes the card along its face normal, and only the part of that push
        // at right angles to the motion is lift, so it never speeds the card up or slows it down. With the normal at
        // angle a to the motion the strength follows sin(2a), full at 45 degrees and none face-on or edge-on.
        var liftScale = dynamicPressure * coefficients.LiftCoeff * (1 + noise.Lift);
        var lift = LiftDirection(velocity.Normalized(), normal.Normalized()) * liftScale;

        // 3a) The twist turns the card about its own normal, so it spins in the plane of its face.
        var twistAngle = MathF.Sin((seconds + twistPhase) * TwistFrequency);
        var twistTorque = normal * twistAngle * coefficients.FlutterTwist * speed * (1 + noise.Twist);

        // 3b) Pitch flutter around the side axis (width-wise): the wing axis, across both the normal and the motion.
        var side = normal.Cross(velocity).Normalized();
        var flipAngle = MathF.Sin((seconds + flipPhase) * PitchFrequency);
        var pitchTorque = side * flipAngle * coefficients.FlutterPitch * speed * (1 + noise.Pitch);

        return new FlutterForces(drag, lift, twistTorque + pitchTorque);
    }

    /// <summary>
    ///     The lift for a unit motion and a unit face normal, as a vector whose length is sin(2a) for the angle a
    ///     between the normal and the motion. It points to the side of the card the air presses on, so a slanted card
    ///     falling slides toward its lower edge, whichever face is up.
    /// </summary>
    private static Vector3 LiftDirection(Vector3 motion, Vector3 normal)
    {
        var along = normal.Dot(motion);
        var across = normal - motion * along;
        // sin(2a) = 2 sin(a) cos(a): across has length sin(a), along has size cos(a), and -sign(along) turns the
        // across part to the face the card moves into.
        return across * (-2f * along);
    }
}
