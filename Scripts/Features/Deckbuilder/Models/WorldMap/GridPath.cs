using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>The cells of the session's exploration path as grid tiles, and the target cell as a tile if there is one.</summary>
internal sealed record GridPath(IReadOnlyList<Vector2I> Tiles, Vector2I? Target);
