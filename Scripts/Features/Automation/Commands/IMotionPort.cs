using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine calls the motion commands make.</summary>
public interface IMotionPort
{
    /// <summary>
    ///     Where the current 3D camera is, what it looks at and what the centre ray meets; null without one.
    /// </summary>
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
