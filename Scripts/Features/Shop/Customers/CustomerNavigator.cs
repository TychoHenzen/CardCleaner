using System;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     Walks a body along the baked navigation mesh toward one target at a time. It calls back once when the body
///     arrives and once when it can make no progress, and stops the body before either call, so a figure that follows
///     the body's velocity stands still. A <see cref="WalkProgress" /> decides; this class reads the agent and the
///     body and moves it.
/// </summary>
internal sealed class CustomerNavigator
{
    // ASSUMPTION: an explicit constructor, not a primary one: the quality gate's function-length rule measures a
    // primary-constructor class as one function spanning its whole body, so it blocks the PR.
    private readonly CharacterBody3D _body;
    private readonly NavigationAgent3D _agent;
    private readonly Action _arrived;
    private readonly Action _blocked;
    private readonly WalkProgress _progress = new();

    public CustomerNavigator(CharacterBody3D body, NavigationAgent3D agent, Action arrived, Action blocked)
    {
        _body = body;
        _agent = agent;
        _arrived = arrived;
        _blocked = blocked;
    }

    /// <summary>Starts a walk to the point on the mesh nearest <paramref name="point" />.</summary>
    public void Start(Vector3 point)
    {
        var target = OnMesh(point);
        // The baked surface lies above the customer's origin (surface y 0.5, origin y 0), and the agent compares
        // waypoints to the origin in 3D. The offset puts the agent's waypoints at the origin's height.
        _agent.PathHeightOffset = OnMesh(_body.GlobalPosition).Y - _body.GlobalPosition.Y;
        _agent.TargetPosition = target;
        _progress.Start(target, _body.GlobalPosition);
    }

    /// <summary>One physics step of the current walk; it raises at most one callback and then returns.</summary>
    public void Step(double delta, float speed, float stuckSeconds)
    {
        _progress.Tick();
        var next = _agent.GetNextPathPosition();
        if (_progress.HasArrived(_body.GlobalPosition))
        {
            Stop(_arrived);
            return;
        }

        if (_progress.IsSettled && _agent.IsNavigationFinished())
        {
            Stop(_blocked);
            return;
        }

        _body.Velocity = WalkProgress.VelocityToward(_body.GlobalPosition, next, speed);
        _body.MoveAndSlide();
        if (_progress.IsStuck(_body.GlobalPosition, delta, stuckSeconds))
            Stop(_blocked);
    }

    private Vector3 OnMesh(Vector3 point) => NavigationServer3D.MapGetClosestPoint(_agent.GetNavigationMap(), point);

    private void Stop(Action then)
    {
        _body.Velocity = Vector3.Zero;
        then();
    }
}
