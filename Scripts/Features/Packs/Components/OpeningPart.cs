using System.Collections.Generic;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Packs.Components;

/// <summary>
///     A moving part of a container's wrapper: a cardboard box's flap or a booster's tear strip. While the container
///     opens (a box's flaps swing open in the hand, a booster tears open there), the part turns by
///     <see cref="OpenRotationDegrees" /> about its own origin (its hinge) and moves by <see cref="OpenOffset" />
///     in its own frame, over the share of the opening from <see cref="StartAt" /> to <see cref="EndAt" />. A part that
///     <see cref="VanishWhenOpen" /> shrinks away over the end of its motion.
/// </summary>
public partial class OpeningPart : Node3D
{
    private Transform3D _rest = Transform3D.Identity;

    [Export]
    public Vector3 OpenRotationDegrees { get; set; }

    [Export]
    public Vector3 OpenOffset { get; set; }

    [Export(PropertyHint.Range, "0,1,0.01")]
    public float StartAt { get; set; }

    [Export(PropertyHint.Range, "0,1,0.01")]
    public float EndAt { get; set; } = 1f;

    [Export]
    public bool VanishWhenOpen { get; set; }

    public override void _Ready() => _rest = Transform;

    /// <summary>Every opening part under <paramref name="node" />, at any depth, in tree order.</summary>
    public static List<OpeningPart> Under(Node node)
    {
        var parts = new List<OpeningPart>();
        Collect(node, parts);
        return parts;
    }

    private static void Collect(Node node, List<OpeningPart> parts)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is OpeningPart part)
                parts.Add(part);
            Collect(child, parts);
        }
    }

    /// <summary>Poses the part at <paramref name="unseal" />, how far the container is open, from 0 to 1.</summary>
    public void Pose(float unseal) =>
        Transform = OpeningPartPose.At(_rest,
            new OpeningPartMotion(OpenRotationDegrees, OpenOffset, StartAt, EndAt, VanishWhenOpen), unseal);
}
