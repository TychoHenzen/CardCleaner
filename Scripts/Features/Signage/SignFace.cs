using Godot;

namespace CardCleaner.Scripts.Features.Signage;

/// <summary>One side of a sign that prints the text: where it sits, which way it faces and how wide it prints.</summary>
/// <param name="Name">The face's name, "Front" or "Back".</param>
/// <param name="Position">Where the text stands, just off the board.</param>
/// <param name="Turn">How far the face is turned about the vertical, in radians.</param>
/// <param name="Width">The width the text wraps at, in font pixels.</param>
/// <param name="Shaded">False for a screen, whose text glows instead of taking the room's light.</param>
public readonly record struct SignFace(string Name, Vector3 Position, float Turn, float Width, bool Shaded);
