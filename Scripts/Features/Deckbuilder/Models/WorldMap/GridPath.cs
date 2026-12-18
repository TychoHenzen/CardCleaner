using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>The session's exploration path as grid tiles, and its target tile if it has one.</summary>
internal sealed record GridPath(IReadOnlyList<Vector2I> Tiles, Vector2I? Target);
