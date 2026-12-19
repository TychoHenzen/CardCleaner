using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>
/// Visibility checker that uses Godot's physics raycasting for line-of-sight.
/// More robust for irregular meshes than sampling, but requires collision shapes
/// to be generated for opaque terrain.
/// </summary>
public class RaycastVisibilityChecker : IVisibilityChecker, ISightProbe
{
    /// <summary>
    /// Physics collision layer for opaque terrain that blocks visibility.
    /// </summary>
    public const uint OpaqueTerrainCollisionLayer = 1u << 15; // Layer 16

    private readonly PhysicsDirectSpaceState2D _spaceState;
    private readonly uint _collisionMask;
    private readonly LineOfSight _lineOfSight;

    /// <summary>
    /// Create a raycast visibility checker.
    /// </summary>
    /// <param name="spaceState">The physics space state to use for raycasting.</param>
    /// <param name="collisionMask">Collision mask for opaque terrain. Defaults to OpaqueTerrainCollisionLayer.</param>
    public RaycastVisibilityChecker(
        PhysicsDirectSpaceState2D spaceState,
        uint collisionMask = OpaqueTerrainCollisionLayer)
    {
        _spaceState = spaceState;
        _collisionMask = collisionMask;
        _lineOfSight = new LineOfSight(this);
    }

    /// <summary>
    /// Create a raycast visibility checker from a World2D.
    /// </summary>
    public static RaycastVisibilityChecker FromWorld(World2D world)
    {
        return new RaycastVisibilityChecker(world.DirectSpaceState);
    }

    public bool CanSee(int fromCellId, int toCellId, IMapData mapData) =>
        _lineOfSight.CanSee(fromCellId, toCellId, mapData);

    public bool CanSee(Vector2 fromPosition, Vector2 toPosition, IMapData mapData) =>
        _lineOfSight.CanSee(fromPosition, toPosition, mapData);

    public SightHit? Cast(Vector2 origin, Vector2 target)
    {
        var query = PhysicsRayQueryParameters2D.Create(origin, target, _collisionMask);

        // Exclude the source and destination areas if needed
        // (they might have collision shapes but we want to see from/to them)
        query.HitFromInside = false;

        var result = _spaceState.IntersectRay(query);
        if (result.Count == 0)
            return null;

        return new SightHit(((Rid)result["rid"]).Id, (int)result["shape"]);
    }

    public bool ShapeContains(SightHit hit, Vector2 point)
    {
        var pointQuery = new PhysicsPointQueryParameters2D
        {
            Position = point,
            CollisionMask = _collisionMask
        };

        foreach (var overlap in _spaceState.IntersectPoint(pointQuery))
        {
            if (((Rid)overlap["rid"]).Id == hit.Body && (int)overlap["shape"] == hit.Shape)
                return true;
        }

        return false;
    }
}
