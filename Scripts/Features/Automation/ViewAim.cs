using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Reads the current camera for aiming (<see cref="IViewAim" />).</summary>
public sealed class ViewAim(Node host) : IAimRig
{
    public Vector3? CameraForward =>
        host.GetTree().Root.GetCamera3D() is { } camera ? AutomationView.Forward(camera) : null;
}
