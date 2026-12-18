using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One cell of the map that the biome overlay tints, and the biome whose color tints it.</summary>
internal readonly record struct TintedCell(Vector2I Cell, string BiomeId);
