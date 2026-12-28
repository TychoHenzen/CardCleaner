using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The player body and navigation map as a walk (<see cref="PathWalk" />) moves and reads them.</summary>
public sealed class PathWalker(Node3D player, IResetCounted resets) : IWalkBody
{
    public Vector3 Position => player.GlobalPosition;

    public int ResetCount => resets.ResetCount;

    public void Forward(string action, bool pressed, float strength) =>
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed, Strength = strength });

    /// <summary>The path between the closest points of the navigation map; empty when there is none.</summary>
    public static Vector3[] PathFor(Node3D player, Vector3 target)
    {
        var map = player.GetWorld3D().NavigationMap;
        var from = NavigationServer3D.MapGetClosestPoint(map, player.GlobalPosition);
        var to = NavigationServer3D.MapGetClosestPoint(map, target);
        return NavigationServer3D.MapGetPath(map, from, to, true);
    }
}
