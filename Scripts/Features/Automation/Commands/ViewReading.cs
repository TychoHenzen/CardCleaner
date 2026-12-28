using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Where the camera is, where it looks and what it looks at.</summary>
public sealed record ViewReading(Vector3 Camera, Vector3 Forward, ViewHit? Hit);
