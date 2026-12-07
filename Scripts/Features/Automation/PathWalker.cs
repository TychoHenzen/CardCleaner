using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;
using static System.FormattableString;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     Walks the player along a navigation path by holding the forward action and steering with mouse motion. It
///     stops when the player is within the stop distance of the goal, and fails when the player stops making
///     progress, is reset (the player controller's stuck and out-of-bounds handling teleports it) or time runs out.
///     The controller says when it reset the player: the ground covered between two process frames cannot, because
///     one slow frame runs many physics steps.
/// </summary>
public sealed class PathWalker
{
    public const float DefaultStopMeters = 0.5f;
    public const string ForwardAction = "ui_up";
    private const float WaypointReachedMeters = 0.35f;
    private const float WalkWhileTurnedDegrees = 35f;
    private const float ProgressMeters = 0.15f;
    private const double StuckSeconds = 2.5;

    private readonly ViewAim _aim;

    // The progress of the walk in hand; commands run one at a time, so one walker serves every walk.
    private Vector3 _anchor;
    private ulong _anchorTime;
    private ulong _deadline;

    public PathWalker(ViewAim aim) => _aim = aim;

    public static Vector3[] PathFor(Node3D player, Vector3 target)
    {
        var map = player.GetWorld3D().NavigationMap;
        var from = NavigationServer3D.MapGetClosestPoint(map, player.GlobalPosition);
        var to = NavigationServer3D.MapGetClosestPoint(map, target);
        var path = NavigationServer3D.MapGetPath(map, from, to, true);
        if (path.Length == 0)
            throw new AutomationException($"no navigation path from {player.GlobalPosition} to {target}");
        return path;
    }

    public async Task<JsonNode?> Walk(AutomationCommands commands, Vector3 target, float stop, double timeout)
    {
        var player = AutomationView.RequirePlayer(commands.Tree) as PlayerController
                     ?? throw new AutomationException("only a PlayerController can walk");
        var path = PathFor(player, target);
        var started = Time.GetTicksMsec();
        try
        {
            await Follow(commands, player, path, target, stop, started + (ulong)(timeout * 1000));
        }
        finally
        {
            Input.ParseInputEvent(new InputEventAction { Action = ForwardAction, Pressed = false });
        }

        return new JsonObject
        {
            ["position"] = VariantJson.ToJson(player.GlobalPosition),
            ["distance"] = System.Math.Round(Flat(target - player.GlobalPosition).Length(), 3),
            ["seconds"] = (Time.GetTicksMsec() - started) / 1000.0,
            ["waypoints"] = path.Length
        };
    }

    private async Task Follow(AutomationCommands commands, PlayerController player, Vector3[] path, Vector3 target,
        float stop, ulong deadline)
    {
        var index = 0;
        var resets = player.ResetCount;
        (_anchor, _anchorTime, _deadline) = (player.GlobalPosition, Time.GetTicksMsec(), deadline);
        while (!Arrived(player.GlobalPosition, path[^1], target, stop))
        {
            var at = player.GlobalPosition;
            CheckProgress(at, target);
            while (index < path.Length - 1 && Flat(path[index] - at).Length() < WaypointReachedMeters)
                index++;
            await Steer(commands, at, path[index]);
            // Checked before the next arrival test, so a reset that lands near the goal does not count as arriving.
            if (player.ResetCount != resets)
                throw new AutomationException(
                    $"the player was moved from {at} to {player.GlobalPosition} (a stuck or bounds reset?)");
        }
    }

    /// <summary>
    ///     Near the target, or at the end of the path: a target off the navigation mesh (inside a shelf, say) can
    ///     never be reached, and the path ends at the nearest walkable point instead. Walk reports the distance left.
    /// </summary>
    private static bool Arrived(Vector3 at, Vector3 pathEnd, Vector3 target, float stop) =>
        Flat(target - at).Length() <= stop
        || Flat(pathEnd - at).Length() <= Mathf.Min(stop, WaypointReachedMeters);

    /// <summary>Fails the walk when time ran out or the player stopped getting anywhere.</summary>
    private void CheckProgress(Vector3 at, Vector3 target)
    {
        var now = Time.GetTicksMsec();
        if (now > _deadline)
            throw new AutomationException(
                Invariant($"timed out at {at}, {Flat(target - at).Length():F2} m from the goal"));
        if (Flat(at - _anchor).Length() >= ProgressMeters)
            (_anchor, _anchorTime) = (at, now);
        else if (now - _anchorTime > StuckSeconds * 1000)
            throw new AutomationException(Invariant($"blocked at {at}: no progress for {StuckSeconds} s"));
    }

    private async Task Steer(AutomationCommands commands, Vector3 at, Vector3 waypoint)
    {
        var before = ViewAim.Angles(commands);
        var wantedYaw = AutomationView.YawPitch(new Vector3(waypoint.X - at.X, 0f, waypoint.Z - at.Z)).X;
        var error = AutomationView.AngleDelta(before.X, wantedYaw);
        var pixels = _aim.PixelsFor(new Vector2(error, 0f));
        if (Mathf.Abs(pixels.X) >= 1f)
            commands.Mouse.Relative(pixels, commands);
        Input.ParseInputEvent(new InputEventAction
            { Action = ForwardAction, Pressed = Mathf.Abs(error) < WalkWhileTurnedDegrees, Strength = 1f });
        await commands.NextFrame();
        var turned = AutomationView.AngleDelta(before.X, ViewAim.Angles(commands).X);
        _aim.Learn(pixels, new Vector2(turned, 0f));
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
