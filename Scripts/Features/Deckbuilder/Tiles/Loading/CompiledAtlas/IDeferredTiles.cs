using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

/// <summary>The atlas coordinates of the transition tiles that are not created yet.</summary>
internal interface IDeferredTiles
{
    bool Contains(Vector2I atlasCoords);

    /// <summary>Removes the coordinates and says whether they were waiting, so a tile is created only once.</summary>
    bool Take(Vector2I atlasCoords);
}
