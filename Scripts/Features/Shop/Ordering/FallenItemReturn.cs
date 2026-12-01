using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     Brings back every card, container (cardboard box, booster box, booster) and card pile or deck under its parent
///     that has fallen out of the world (<see cref="WorldLimits.HasFallen" />), each physics frame. A fallen item goes
///     upright onto the next free cell of <see cref="DeliveryPoint" />, as a delivery would, or when the area is full
///     it is let go over the marker at its <see cref="DeliveryMarker.MaxStackHeight" />. It keeps its node, so its
///     price and contents stay as they were. A held item, one in a slot and one at rest is left alone.
/// </summary>
public partial class FallenItemReturn : Node
{
    private static readonly string[] ItemGroups = ["Cards", "card_containers", "card_bundles"];

    /// <summary>The delivery area a fallen item is brought back to. Without one nothing is brought back.</summary>
    [Export]
    public DeliveryMarker? DeliveryPoint { get; set; }

    public override void _Ready()
    {
        if (DeliveryPoint == null)
            ILog.Error($"{nameof(DeliveryPoint)} not assigned to {Name}");
    }

    public override void _PhysicsProcess(double delta) => ReturnFallen();

    /// <summary>Moves every fallen item under this node's parent onto <see cref="DeliveryPoint" />.</summary>
    public void ReturnFallen()
    {
        if (DeliveryPoint is not { } marker || GetParent() is not { } scope)
            return;

        foreach (var body in FallenUnder(scope).ToList())
            MoveOnto(marker, body);
    }

    private IEnumerable<RigidBody3D> FallenUnder(Node scope) =>
        ItemGroups
            .SelectMany(group => GetTree().GetNodesInGroup(group).OfType<RigidBody3D>())
            .Where(body => scope.IsAncestorOf(body) && IsFree(body) && WorldLimits.HasFallen(body.GlobalPosition.Y));

    // ASSUMPTION: holders freeze what they hold.
    private static bool IsFree(RigidBody3D body) =>
        !body.IsQueuedForDeletion() && !body.Freeze && body.CollisionLayer != 0 && !HasCameraAbove(body);

    private static bool HasCameraAbove(Node node)
    {
        for (var parent = node.GetParent(); parent != null; parent = parent.GetParent())
        {
            if (parent is Camera3D)
                return true;
        }

        return false;
    }

    private static void MoveOnto(DeliveryMarker marker, RigidBody3D body)
    {
        var fellTo = body.GlobalPosition;
        var target = marker.FindPlacement(body) is { } cell
            ? marker.GlobalPosition + marker.SlotOffset(cell.Slot) + Vector3.Up * cell.Lift
            : marker.GlobalPosition + Vector3.Up * marker.MaxStackHeight;
        body.GlobalTransform = new Transform3D(Basis.Identity, target);
        body.LinearVelocity = Vector3.Zero;
        body.AngularVelocity = Vector3.Zero;
        marker.Track(body);
        ILog.Warning($"{body.Name} fell below y {WorldLimits.FallLimitY} at {fellTo}; moved onto {marker.Name}");
    }
}
