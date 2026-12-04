using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

public readonly record struct TileRenderCoordinates(int SourceId, Vector2I AtlasCoords);
