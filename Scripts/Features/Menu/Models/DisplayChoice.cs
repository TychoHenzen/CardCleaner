using Godot;

namespace CardCleaner.Scripts.Features.Menu.Models;

/// <summary>The window the options ask for; <see cref="Size" /> is null in fullscreen.</summary>
public sealed record DisplayChoice(bool Fullscreen, Vector2I? Size, bool Vsync);
