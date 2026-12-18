using Godot;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>A physics ray hit: which collision object and which of its shapes the ray struck.</summary>
public readonly record struct SightHit(ulong Body, int Shape);

/// <summary>The two physics questions line of sight asks. The engine answers them.</summary>
public interface ISightProbe
{
    /// <summary>The first opaque shape the ray strikes on its way from the origin to the target, if any.</summary>
    SightHit? Cast(Vector2 origin, Vector2 target);

    /// <summary>Whether the struck shape also contains the point.</summary>
    bool ShapeContains(SightHit hit, Vector2 point);
}
