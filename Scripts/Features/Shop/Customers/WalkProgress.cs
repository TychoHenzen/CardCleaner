using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     What a walk toward one target decides, from the positions the <see cref="CustomerNavigator" /> reads off the
///     body: whether the body has arrived, how long the path has had to settle, which way and how fast it heads, and
///     whether it has made no progress for too long. It touches no node.
/// </summary>
internal sealed class WalkProgress
{
    private const float ArriveMeters = 0.6f;
    private const float ProgressMeters = 0.1f;
    private const int PathSettleFrames = 3;
    private const float MinHeadingSquared = 0.0001f;

    private Vector3 _target;
    private Vector3 _anchor;
    private int _framesSinceTarget;
    private float _stuckElapsed;

    /// <summary>True from the fourth step of a walk on: the path has settled, so "finished" means no way on.</summary>
    public bool IsSettled => _framesSinceTarget > PathSettleFrames;

    /// <summary>Starts a walk to <paramref name="target" /> from <paramref name="position" />.</summary>
    public void Start(Vector3 target, Vector3 position)
    {
        _target = target;
        _framesSinceTarget = 0;
        _anchor = position;
        _stuckElapsed = 0f;
    }

    /// <summary>Counts one physics step of the walk.</summary>
    public void Tick() => _framesSinceTarget++;

    /// <summary>True when <paramref name="position" /> is within arriving range of the target, seen from above.</summary>
    public bool HasArrived(Vector3 position) => Flat(_target - position).Length() <= ArriveMeters;

    /// <summary>The velocity that heads from <paramref name="position" /> to <paramref name="next" /> at speed.</summary>
    public static Vector3 VelocityToward(Vector3 position, Vector3 next, float speed)
    {
        var heading = Flat(next - position);
        if (heading.LengthSquared() <= MinHeadingSquared)
            return Vector3.Zero;

        var direction = heading.Normalized();
        return new Vector3(direction.X, 0f, direction.Y) * speed;
    }

    /// <summary>
    ///     Counts <paramref name="delta" /> seconds since the body last moved a tenth of a metre, and is true once
    ///     that reaches <paramref name="stuckSeconds" />.
    /// </summary>
    public bool IsStuck(Vector3 position, double delta, float stuckSeconds)
    {
        _stuckElapsed += (float)delta;
        if (Flat(position - _anchor).Length() >= ProgressMeters)
        {
            _anchor = position;
            _stuckElapsed = 0f;
            return false;
        }

        return _stuckElapsed >= stuckSeconds;
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
