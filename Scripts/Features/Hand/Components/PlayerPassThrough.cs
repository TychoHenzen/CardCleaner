using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     Lets a body put down right against a wall fall past the player. There is no room for it between the two, so with
///     collision it would come to rest on the player's shoulders, or shove them away from the wall. As a child of the
///     body it keeps the body and the player passing through each other while the body is over, under or inside them,
///     seen from above; once the body is clear of them they collide again and this node is gone.
/// </summary>
internal sealed partial class PlayerPassThrough : Node
{
    private PhysicsBody3D _body = null!;
    private PhysicsBody3D _player = null!;

    /// <summary>
    ///     Makes <paramref name="body" /> and the player, the physics body <paramref name="eye" /> hangs under, pass
    ///     through each other until the body is clear of them.
    /// </summary>
    public static void Start(PhysicsBody3D body, Node eye)
    {
        if (body.GetChildren().OfType<PlayerPassThrough>().Any(running => !running.IsQueuedForDeletion()))
            return;

        for (var node = eye.GetParent(); node != null; node = node.GetParent())
        {
            if (node is not PhysicsBody3D player)
                continue;

            body.AddCollisionExceptionWith(player);
            player.AddCollisionExceptionWith(body);
            body.AddChild(new PlayerPassThrough { Name = nameof(PlayerPassThrough), _body = body, _player = player });
            return;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsQueuedForDeletion())
            return;

        if (IsInstanceValid(_player))
        {
            if (Footprint(_player).Intersects(Footprint(_body)))
                return;

            _body.RemoveCollisionExceptionWith(_player);
            _player.RemoveCollisionExceptionWith(_body);
        }

        QueueFree();
    }

    // The ground a body's collision shapes cover, seen from above.
    private static Rect2 Footprint(Node3D body)
    {
        var points = body.GetChildren().OfType<CollisionShape3D>().Where(node => node.Shape != null)
            .SelectMany(node =>
            {
                var bounds = node.Shape.GetDebugMesh().GetAabb();
                var pose = node.GlobalTransform;
                return Enumerable.Range(0, 8).Select(i => pose * bounds.GetEndpoint(i));
            })
            .Select(point => new Vector2(point.X, point.Z))
            .ToList();
        return points.Count == 0
            ? new Rect2(body.GlobalPosition.X, body.GlobalPosition.Z, 0f, 0f)
            : points.Skip(1).Aggregate(new Rect2(points[0], Vector2.Zero), (rect, point) => rect.Expand(point));
    }
}
