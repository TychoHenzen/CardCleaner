using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>Where the highlight box round a bundle goes: its size and the height of its middle.</summary>
public readonly record struct BundleOutline(Vector3 Size, Vector3 Position);
