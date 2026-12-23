using Godot;

namespace CardCleaner.Scripts.Features.Signage;

/// <summary>A printed side of a sign. <c>Turn</c> is in radians, <c>Width</c> (the wrap) in font pixels.</summary>
public readonly record struct SignFace(string Name, Vector3 Position, float Turn, float Width, bool Shaded);
