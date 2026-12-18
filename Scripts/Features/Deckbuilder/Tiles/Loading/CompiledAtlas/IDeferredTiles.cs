using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

/// <summary>The atlas coordinates of the transition tiles that are not created yet.</summary>
internal interface IDeferredTiles
{
    bool Contains(Vector2I atlasCoords);

    /// <summary>Removes the coordinates and says whether they were waiting, so a tile is created only once.</summary>
    bool Take(Vector2I atlasCoords);
}

internal static class DeferredTileSets
{
    internal static IDeferredTiles Create(HashSet<Vector2I> deferred) => new DeferredTiles(deferred);

    private sealed class DeferredTiles(HashSet<Vector2I> deferred) : IDeferredTiles
    {
        public bool Contains(Vector2I atlasCoords) => deferred.Contains(atlasCoords);

        public bool Take(Vector2I atlasCoords) => deferred.Remove(atlasCoords);
    }
}
