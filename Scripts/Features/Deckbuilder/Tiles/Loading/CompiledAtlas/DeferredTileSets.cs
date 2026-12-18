using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

internal static class DeferredTileSets
{
    internal static IDeferredTiles Create(HashSet<Vector2I> deferred) => new DeferredTiles(deferred);

    private sealed class DeferredTiles(HashSet<Vector2I> deferred) : IDeferredTiles
    {
        public bool Contains(Vector2I atlasCoords) => deferred.Contains(atlasCoords);

        public bool Take(Vector2I atlasCoords) => deferred.Remove(atlasCoords);
    }
}
