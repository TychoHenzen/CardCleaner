using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>What a walk to one waypoint did to the player: whether it arrived and how it moved vertically.</summary>
public readonly record struct WalkResult(bool Arrived, float MinY, float MaxY, int AirborneFrames, int Frames);

/// <summary>
/// Drives the production player through PlayerController's own movement loop (input action, MoveAndSlide,
/// gravity) by yawing the body towards a target and holding "ui_up".
/// </summary>
public static class PlayerWalker
{
    public const float ArrivalDistance = 0.25f;
    public const int MaxFramesPerWaypoint = 600;

    // ASSUMPTION: a body that walks at 5 m/s has stopped when it gains less than half a metre over the stall window.
    public const float StallDistance = 0.5f;

    public static async Task<WalkResult> WalkTo(
        CharacterBody3D player, Vector2 target, int maxFrames = MaxFramesPerWaypoint)
    {
        var minY = player.GlobalPosition.Y;
        var maxY = minY;
        var airborne = 0;

        for (var frame = 0; frame < maxFrames; frame++)
        {
            var offset = target - new Vector2(player.GlobalPosition.X, player.GlobalPosition.Z);
            if (offset.Length() < ArrivalDistance)
            {
                Input.ActionRelease("ui_up");
                return new WalkResult(true, minY, maxY, airborne, frame);
            }

            // "ui_up" moves along local -Z, so yaw the body until -Z points at the waypoint.
            player.Rotation = new Vector3(0f, Mathf.Atan2(-offset.X, -offset.Y), 0f);
            Input.ActionPress("ui_up");
            await ISceneRunner.SyncPhysicsFrame;

            minY = Mathf.Min(minY, player.GlobalPosition.Y);
            maxY = Mathf.Max(maxY, player.GlobalPosition.Y);
            if (!player.IsOnFloor())
                airborne++;
        }

        Input.ActionRelease("ui_up");
        return new WalkResult(false, minY, maxY, airborne, maxFrames);
    }

    /// <summary>
    /// Walks like <see cref="WalkTo" /> and jumps again at every landing: "ui_accept" is pressed once when the body
    /// stands on a floor and let go once it is in the air, because PlayerController jumps only on a fresh press (a
    /// release and a press in the same frame never reads as one). The jump that a last press starts still happens
    /// after this returns. Returns when the body arrives, or, as <c>Arrived</c> false, when it has made no progress of
    /// <see cref="StallDistance" /> over <paramref name="stallFrames" /> frames, which is how a wall it cannot get
    /// past shows.
    /// </summary>
    public static async Task<WalkResult> JumpTo(
        CharacterBody3D player, Vector2 target, int maxFrames, int stallFrames)
    {
        var minY = player.GlobalPosition.Y;
        var maxY = minY;
        var airborne = 0;
        var anchor = Flat(player);
        var anchorFrame = 0;

        for (var frame = 0; frame < maxFrames; frame++)
        {
            var offset = target - Flat(player);
            if (offset.Length() < ArrivalDistance)
                return Finish(new WalkResult(true, minY, maxY, airborne, frame));

            player.Rotation = new Vector3(0f, Mathf.Atan2(-offset.X, -offset.Y), 0f);
            Input.ActionPress("ui_up");
            if (!player.IsOnFloor())
                Input.ActionRelease("ui_accept");
            else if (!Input.IsActionPressed("ui_accept"))
                Input.ActionPress("ui_accept");

            await ISceneRunner.SyncPhysicsFrame;

            minY = Mathf.Min(minY, player.GlobalPosition.Y);
            maxY = Mathf.Max(maxY, player.GlobalPosition.Y);
            if (!player.IsOnFloor())
                airborne++;

            if (Flat(player).DistanceTo(anchor) > StallDistance)
            {
                anchor = Flat(player);
                anchorFrame = frame;
            }
            else if (frame - anchorFrame >= stallFrames)
            {
                return Finish(new WalkResult(false, minY, maxY, airborne, frame));
            }
        }

        return Finish(new WalkResult(false, minY, maxY, airborne, maxFrames));
    }

    /// <summary>The input a walk or a jump walk holds down, let go.</summary>
    public static void ReleaseInput()
    {
        Input.ActionRelease("ui_up");
        Input.ActionRelease("ui_accept");
    }

    private static WalkResult Finish(WalkResult result)
    {
        ReleaseInput();
        return result;
    }

    private static Vector2 Flat(Node3D body) => new(body.GlobalPosition.X, body.GlobalPosition.Z);
}
