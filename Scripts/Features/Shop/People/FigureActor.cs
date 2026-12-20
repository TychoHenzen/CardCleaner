using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>
///     What a <see cref="HumanFigure" /> decides while it moves and acts, with no engine call: which loop its speed
///     asks for, which way its body turns, whether a one-shot action may start, and which loop comes back when the
///     action ends. The node does the turning and the playing it asks for.
/// </summary>
internal sealed class FigureActor
{
    private FigureClip? _action;
    private FigureClip _loop = FigureClip.Idle;
    private Vector3? _facePoint;

    private const float FacingMeters = 0.01f;

    /// <summary>What the figure is doing: a one-shot action until it ends, else its loop.</summary>
    public FigureClip Playing => _action ?? _loop;

    /// <summary>The speed the loop restarts at when an action ends.</summary>
    public float RestartSpeed => _loop == FigureClip.Walk ? FigureMotion.WalkingSpeed : 0f;

    /// <summary>Turns toward <paramref name="point" /> the next time the figure stands still.</summary>
    public void FaceToward(Vector3 point) => _facePoint = point;

    /// <summary>Forgets the action a model was playing; a new model starts with none.</summary>
    public void ClearAction() => _action = null;

    /// <summary>
    ///     One frame of movement: the yaw <paramref name="bodyYaw" /> turns to, walking down its velocity or, while
    ///     standing, toward the point set by <see cref="FaceToward" />, at most <paramref name="turnDegrees" /> a
    ///     second, and the speed. The loop follows the speed.
    /// </summary>
    public FigureFrame Follow(
        Vector3 bodyPosition, float bodyYaw, Vector3 velocity, double delta, float turnDegrees)
    {
        var flat = new Vector2(velocity.X, velocity.Z);
        var speed = flat.Length();
        float? yaw = null;
        if (TargetYaw(bodyPosition, flat, speed) is { } target)
        {
            var step = CoreMath.DegToRad(turnDegrees) * (float)delta;
            yaw = FigureMotion.TurnToward(bodyYaw, target, step);
        }

        _loop = FigureMotion.LoopFor(speed);
        return new FigureFrame(yaw, speed);
    }

    /// <summary>
    ///     Starts <paramref name="clip" /> as the one-shot action. False, with nothing started, for a loop clip.
    /// </summary>
    public bool TryAct(FigureClip clip)
    {
        if (FigureMotion.Loops(clip))
            return false;

        _action = clip;
        return true;
    }

    /// <summary>
    ///     Ends the action when <paramref name="finished" /> is the clip that plays it. False when no action plays or
    ///     another clip finished.
    /// </summary>
    public bool EndAction(string finished, FigureClipNames names)
    {
        if (_action is not { } action || finished != names.For(action))
            return false;

        _action = null;
        return true;
    }

    /// <summary>The loop to play at <paramref name="speed" />, or null while an action plays.</summary>
    public FigureLoop? NextLoop(float speed, float walkClipSpeed)
    {
        if (_action != null)
            return null;

        return new FigureLoop(_loop, _loop == FigureClip.Walk ? FigureMotion.WalkPlayback(speed, walkClipSpeed) : 1f);
    }

    // Walking, the body turns down its walk and forgets the face point; standing, it turns to that point, if any.
    private float? TargetYaw(Vector3 bodyPosition, Vector2 flat, float speed)
    {
        if (speed >= FigureMotion.WalkingSpeed)
        {
            _facePoint = null;
            return FigureMotion.YawToward(flat.X, flat.Y);
        }

        if (_facePoint is not { } point)
            return null;

        var toPoint = point - bodyPosition;
        return new Vector2(toPoint.X, toPoint.Z).Length() > FacingMeters
            ? FigureMotion.YawToward(toPoint.X, toPoint.Z)
            : null;
    }
}
