using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One cell of the terrain layer, and the atlas tile it shows.</summary>
internal readonly record struct TerrainCell(Vector2I Cell, int SourceId, Vector2I AtlasCoords);
