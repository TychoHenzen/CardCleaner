using System;
using Godot;

namespace CardCleaner.Scripts.Features.Packs.Models;

/// <summary>What an opening part (a box's flap, a booster's tear strip) is set to, as one value.</summary>
public readonly record struct OpeningPartMotion(
    Vector3 RotationDegrees, Vector3 Offset, float StartAt, float EndAt, bool VanishWhenOpen);

/// <summary>
///     Where a moving part of a container's wrapper lies while the container opens. The part turns about its own
///     origin (its hinge) and moves in its own frame, over the share of the opening from
///     <see cref="OpeningPartMotion.StartAt" /> to <see cref="OpeningPartMotion.EndAt" />, and a part that vanishes
///     shrinks away over the end of its motion.
/// </summary>
public static class OpeningPartPose
{
    private const float SmallestScale = 0.01f;
    private const float VanishFrom = 0.6f;

    /// <summary>The pose from the <paramref name="rest" /> pose, <paramref name="unseal" /> open (0 to 1).</summary>
    public static Transform3D At(Transform3D rest, OpeningPartMotion motion, float unseal)
    {
        var span = MathF.Max(motion.EndAt - motion.StartAt, 1e-4f);
        var own = Math.Clamp((unseal - motion.StartAt) / span, 0f, 1f);
        var eased = OpeningTime.Ease(own);
        var turn = Basis.FromEuler(motion.RotationDegrees * (MathF.PI / 180f) * eased);
        var basis = rest.Basis * turn;
        if (motion.VanishWhenOpen)
            basis = basis.Scaled(Vector3.One * MathF.Max(SmallestScale, 1f - OpeningTime.Ease(
                (own - VanishFrom) / (1f - VanishFrom))));

        return new Transform3D(basis, rest.Origin + rest.Basis * (motion.Offset * eased));
    }
}
