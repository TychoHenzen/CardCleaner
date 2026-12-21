using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Numerics;
using Godot;
using static System.FormattableString;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The player a walk moves: its controller's position and reset count, paths and the forward action.</summary>
public interface IWalkBody
{
    Vector3 Position { get; }

    /// <summary>How often the controller's stuck and out-of-bounds handling has teleported the player.</summary>
    int ResetCount { get; }

    /// <summary>Holds or releases the forward action.</summary>
    void Forward(string action, bool pressed, float strength);
}

/// <summary>
///     Walks the player along a navigation path by holding the forward action and steering with mouse motion. It stops
///     when the player is within the stop distance of the goal, and fails when the player stops making progress, is
///     reset or time runs out. The controller says when it reset the player: the ground covered between two process
///     frames cannot, because one slow frame runs many physics steps.
/// </summary>
public static class PathWalk
{
    public const float DefaultStopMeters = 0.5f;
    public const string ForwardAction = "ui_up";
    private const float WaypointReachedMeters = 0.35f;
    private const float WalkWhileTurnedDegrees = 35f;
    private const float ProgressMeters = 0.15f;
    private const double StuckSeconds = 2.5;

    public static async Task<JsonNode?> Walk(WalkRig rig, Vector3[] path, Vector3 target, float stop, double timeout)
    {
        var body = rig.Body;
        var started = rig.Session.TicksMsec;
        try
        {
            await Follow(rig, path, target, stop, started + (ulong)(timeout * 1000));
        }
        finally
        {
            body.Forward(ForwardAction, false, 1f);
        }

        return new JsonObject
        {
            ["position"] = AutomationJson.Of(body.Position),
            ["distance"] = System.Math.Round(Flat(target - body.Position).Length(), 3),
            ["seconds"] = (rig.Session.TicksMsec - started) / 1000.0,
            ["waypoints"] = path.Length
        };
    }

    private static async Task Follow(WalkRig rig, Vector3[] path, Vector3 target, float stop, ulong deadline)
    {
        var index = 0;
        var resets = rig.Body.ResetCount;
        var progress = new Progress(rig.Body.Position, rig.Session.TicksMsec);
        while (!Arrived(rig.Body.Position, path[^1], target, stop))
        {
            var at = rig.Body.Position;
            progress = Check(progress, at, target, rig.Session.TicksMsec, deadline);
            while (index < path.Length - 1 && Flat(path[index] - at).Length() < WaypointReachedMeters)
                index++;
            await Steer(rig, at, path[index]);
            // Checked before the next arrival test, so a reset that lands near the goal does not count as arriving.
            if (rig.Body.ResetCount != resets)
                throw new AutomationException(
                    $"the player was moved from {at} to {rig.Body.Position} (a stuck or bounds reset?)");
        }
    }

    // Near the target, or at the end of the path: a target off the navigation mesh (inside a shelf, say) can never be
    // reached, and the path ends at the nearest walkable point instead. Walk reports the distance left.
    private static bool Arrived(Vector3 at, Vector3 pathEnd, Vector3 target, float stop) =>
        Flat(target - at).Length() <= stop
        || Flat(pathEnd - at).Length() <= CoreMath.Min(stop, WaypointReachedMeters);

    // Fails the walk when time ran out or the player stopped getting anywhere.
    private static Progress Check(Progress progress, Vector3 at, Vector3 target, ulong now, ulong deadline)
    {
        if (now > deadline)
            throw new AutomationException(
                Invariant($"timed out at {at}, {Flat(target - at).Length():F2} m from the goal"));
        if (Flat(at - progress.Anchor).Length() >= ProgressMeters)
            return new Progress(at, now);
        if (now - progress.Since > StuckSeconds * 1000)
            throw new AutomationException(Invariant($"blocked at {at}: no progress for {StuckSeconds} s"));
        return progress;
    }

    private static async Task Steer(WalkRig rig, Vector3 at, Vector3 waypoint)
    {
        var before = rig.Aim.Angles;
        var wantedYaw = ViewMath.YawPitch(new Vector3(waypoint.X - at.X, 0f, waypoint.Z - at.Z)).X;
        var error = ViewMath.AngleDelta(before.X, wantedYaw);
        var pixels = rig.Aim.PixelsFor(new Vector2(error, 0f));
        if (CoreMath.Abs(pixels.X) >= 1f)
            rig.Mouse.Relative(pixels);
        rig.Body.Forward(ForwardAction, CoreMath.Abs(error) < WalkWhileTurnedDegrees, 1f);
        await rig.Clock.NextFrame();
        var turned = ViewMath.AngleDelta(before.X, rig.Aim.Angles.X);
        rig.Aim.Learn(pixels, new Vector2(turned, 0f));
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    // Where and when the player last got somewhere.
    private sealed record Progress(Vector3 Anchor, ulong Since);
}

/// <summary>What one walk moves and reads.</summary>
public sealed record WalkRig(IWalkBody Body, IViewAim Aim, IPointer Mouse, IFrameClock Clock, ISessionPort Session);
