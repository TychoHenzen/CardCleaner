using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Reads the camera, the player and the targets of the running tree for the motion commands.</summary>
public sealed class MotionCommands(Node host) : IMotionPort
{
    public Vector3? PlayerPosition => AutomationView.FindPlayer(host.GetTree())?.GlobalPosition;

    public IWalkBody? Walker =>
        AutomationView.FindPlayer(host.GetTree()) is IResetCounted and Node3D player
            ? new PathWalker(player, (IResetCounted)player)
            : null;

    public double InteractionScanSeconds => InteractionTiming.RaycastInterval;

    public int PhysicsTicksPerSecond => Engine.PhysicsTicksPerSecond;

    public ViewReading? Reading() => AutomationView.Reading(host.GetTree());

    public Vector3[] PathTo(Vector3 target) =>
        AutomationView.FindPlayer(host.GetTree()) is { } player ? PathWalker.PathFor(player, target) : [];

    public TargetNode? Target(string path) =>
        AutomationView.ResolveNode(host.GetTree(), path) is { } node
            ? new TargetNode(node.GetClass(), node is Node3D spatial ? spatial.GlobalPosition : null)
            : null;
}
