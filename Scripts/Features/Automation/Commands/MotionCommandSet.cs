using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the motion commands make.</summary>
public interface IMotionPort
{
    /// <summary>Where the current 3D camera is, what it looks at and what the centre ray meets; null without one.</summary>
    ViewReading? Reading();

    /// <summary>The player's global position, or null when no node is in the player group.</summary>
    Vector3? PlayerPosition { get; }

    /// <summary>The player as one that can walk, or null when it has no player controller.</summary>
    IWalkBody? Walker { get; }

    /// <summary>The navigation path from the player to the point, empty when there is none.</summary>
    Vector3[] PathTo(Vector3 target);

    /// <summary>The node at a path, or null.</summary>
    TargetNode? Target(string path);

    /// <summary>Seconds between two scans of the interaction system, which picks its target on them.</summary>
    double InteractionScanSeconds { get; }

    int PhysicsTicksPerSecond { get; }
}

/// <summary>
///     Symbolic movement built from real input: aiming sends mouse motion, walking holds the forward action and steers
///     with mouse motion along a path from the navigation map, so the player controller does the moving.
/// </summary>
public static class MotionCommandSet
{
    private const float DefaultToleranceDegrees = 1f;
    private const float UseDistanceMeters = 1.6f;
    private const double DefaultWalkSeconds = 30;

    public static void Register(ICommandTable table, MotionRig rig)
    {
        table.Add(new AutomationCommand("look", "{yaw?, pitch?, tolerance?} turns the view to absolute degrees "
                                               + "(yaw 0 looks along -Z, positive left; pitch positive up)",
            args => Look(rig, args)));
        table.Add(new AutomationCommand("look_at", "{target: [x,y,z] | node: path, tolerance?} aims the camera "
                                                  + "centre at a point; reports what the centre ray hits",
            args => LookAt(rig, args)));
        table.Add(new AutomationCommand("nav_path", "{target | node} -> the navigation path from the player",
            args => Task.FromResult<JsonNode?>(NavPath(rig.Motion, args))));
        table.Add(new AutomationCommand("walk_to",
            "{target | node, stop?: m (0.5), timeout?: s (30)} walks the player there with forward + mouse look",
            args => Walk(rig, ResolveTarget(rig.Motion, args), (float)args.Number("stop", PathWalk.DefaultStopMeters),
                args.Number("timeout", DefaultWalkSeconds))));
        table.Add(new AutomationCommand("use",
            "{node, distance?: m (1.6), button?: left} walks near a node, aims at it and clicks (the interact input)",
            args => Use(rig, args)));
    }

    private static Vector3 ResolveTarget(IMotionPort motion, JsonObject args) =>
        NodeResolution.Target(args, motion.Target);

    private static async Task<JsonNode?> Look(MotionRig rig, JsonObject args)
    {
        var now = rig.Aim.Angles;
        var yaw = (float)args.Number("yaw", now.X);
        var pitch = (float?)args.OptionalNumber("pitch");
        return await AimAndDescribe(rig, yaw, pitch, args);
    }

    private static async Task<JsonNode?> LookAt(MotionRig rig, JsonObject args)
    {
        var target = ResolveTarget(rig.Motion, args);
        var wanted = ViewMath.YawPitch(target - Reading(rig.Motion).Camera);
        return await AimAndDescribe(rig, wanted.X, wanted.Y, args);
    }

    private static ViewReading Reading(IMotionPort motion) =>
        motion.Reading() ?? throw new AutomationException("no current 3D camera");

    private static async Task<JsonNode?> AimAndDescribe(MotionRig rig, float yaw, float? pitch, JsonObject args)
    {
        var tolerance = (float)args.Number("tolerance", DefaultToleranceDegrees);
        var (_, pitchLimited) = await rig.Aim.Aim(yaw, pitch, tolerance);
        var view = ViewMath.Describe(Reading(rig.Motion));
        view["pitch_limited"] = pitchLimited;
        view["gain"] = AutomationJson.Of(rig.Aim.Gain);
        return view;
    }

    private static Vector3 RequirePlayer(IMotionPort motion) =>
        motion.PlayerPosition
        ?? throw new AutomationException($"no node in the \"{ViewMath.PlayerGroup}\" group");

    private static Vector3[] PathFor(IMotionPort motion, Vector3 from, Vector3 target)
    {
        var path = motion.PathTo(target);
        return path.Length > 0 ? path : throw new AutomationException($"no navigation path from {from} to {target}");
    }

    private static JsonNode NavPath(IMotionPort motion, JsonObject args)
    {
        var player = RequirePlayer(motion);
        var path = PathFor(motion, player, ResolveTarget(motion, args));
        var length = 0f;
        for (var i = 1; i < path.Length; i++)
            length += path[i - 1].DistanceTo(path[i]);
        var points = new JsonArray();
        foreach (var point in path)
            points.Add(AutomationJson.Of(point));
        return new JsonObject { ["points"] = points, ["length"] = Math.Round(length, 3) };
    }

    private static async Task<JsonNode?> Walk(MotionRig rig, Vector3 target, float stop, double timeout)
    {
        var position = RequirePlayer(rig.Motion);
        var body = rig.Motion.Walker ?? throw new AutomationException("only a PlayerController can walk");
        var path = PathFor(rig.Motion, position, target);
        var walk = new WalkRig(body, rig.Aim, rig.Mouse, rig.Clock, rig.Session);
        return await PathWalk.Walk(walk, path, target, stop, timeout);
    }

    private static async Task<JsonNode?> Use(MotionRig rig, JsonObject args)
    {
        var node = args.RequiredString("node");
        var target = ResolveTarget(rig.Motion, args);
        var walked = await Walk(rig, target, (float)args.Number("distance", UseDistanceMeters), DefaultWalkSeconds);
        var view = await LookAt(rig, new JsonObject { ["node"] = node });
        await WaitForInteractionScan(rig);
        var click = await rig.Mouse.Click(new JsonObject { ["button"] = args.OptionalString("button") });
        return new JsonObject { ["walk"] = walked, ["view"] = view, ["click"] = click };
    }

    // The interaction system picks its target on a physics-time scan, so a click sent right after aiming can reach
    // the previous target. Waiting out two scan intervals of physics frames guarantees a scan of the new aim,
    // whatever the render rate.
    private static async Task WaitForInteractionScan(MotionRig rig)
    {
        var frames = (int)Math.Ceiling(2 * rig.Motion.InteractionScanSeconds * rig.Motion.PhysicsTicksPerSecond);
        for (var i = 0; i < frames + 1; i++)
            await rig.Clock.NextPhysicsFrame();
    }
}

/// <summary>What the motion commands move and read.</summary>
public sealed record MotionRig(IMotionPort Motion, IViewAim Aim, IPointer Mouse, IFrameClock Clock,
    ISessionPort Session);
