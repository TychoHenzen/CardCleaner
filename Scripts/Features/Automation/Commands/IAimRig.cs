using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The engine's reading of where the camera looks.</summary>
public interface IAimRig
{
    /// <summary>The forward direction of the current 3D camera, or null when there is none.</summary>
    Vector3? CameraForward { get; }
}
