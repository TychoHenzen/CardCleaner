using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>What the centre ray of the camera meets.</summary>
public sealed record ViewHit(JsonNode? Collider, Vector3 Position);
