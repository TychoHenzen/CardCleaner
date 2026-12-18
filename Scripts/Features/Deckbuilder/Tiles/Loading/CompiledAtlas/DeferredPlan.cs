using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

/// <summary>The transition tiles that wait for a cell to show them, and how many coordinates already hold a tile.</summary>
internal sealed record DeferredPlan(HashSet<Vector2I> Deferred, int AlreadyTiles);
