using CardCleaner.Scripts.Core.Enumeration;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>One cell of the decoration, structure or effect layer, and the atlas tile it shows.</summary>
internal readonly record struct NonTerrainCell(TileLayer Layer, Vector2I Cell, int SourceId, Vector2I AtlasCoords);
