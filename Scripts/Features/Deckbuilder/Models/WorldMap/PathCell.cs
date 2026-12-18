using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>One cell of the path overlay and the id of the tile it shows.</summary>
internal readonly record struct PathCell(Vector2I Cell, string TileId);
