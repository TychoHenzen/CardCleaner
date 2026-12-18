using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>Where the strip, its name label and its percentage label sit inside the strips container.</summary>
internal readonly record struct BiomeStripBounds(Rect2 Strip, Rect2 Name, Rect2 Percent);
