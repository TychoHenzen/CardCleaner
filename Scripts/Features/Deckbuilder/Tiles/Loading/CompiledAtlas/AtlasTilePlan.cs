using System;
using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

/// <summary>
/// Decides which transition tiles of the compiled atlas wait until a cell shows them, and words what the loader
/// logs about the tiles it creates.
/// </summary>
internal static class AtlasTilePlan
{
    /// <summary>
    /// The in-bounds coordinates that hold no tile yet, and how many in-bounds coordinates already hold one.
    /// </summary>
    internal static (HashSet<Vector2I> Deferred, int AlreadyTiles) Defer(
        IEnumerable<Vector2I> coordinates, Func<Vector2I, bool> hasTile, Vector2I regionSize, Vector2I textureSize)
    {
        var deferred = new HashSet<Vector2I>();
        var alreadyTiles = 0;
        foreach (var atlasCoords in coordinates)
        {
            if (!InsideTexture(atlasCoords, regionSize, textureSize))
                continue;

            if (hasTile(atlasCoords))
                alreadyTiles++;
            else
                deferred.Add(atlasCoords);
        }

        return (deferred, alreadyTiles);
    }

    /// <summary>Whether the tile at these atlas coordinates starts inside the texture.</summary>
    internal static bool InsideTexture(Vector2I atlasCoords, Vector2I regionSize, Vector2I textureSize) =>
        atlasCoords.X >= 0 && atlasCoords.Y >= 0
        && atlasCoords.X * regionSize.X < textureSize.X
        && atlasCoords.Y * regionSize.Y < textureSize.Y;

    internal static string DeferredMessage(int deferredCount) =>
        $"[CompiledAtlasLoader] Deferred {deferredCount} additional tiles from transition_map until a cell shows them";

    internal static string TransitionCountsMessage(int deferredCount, int alreadyTiles) =>
        $"[CompiledAtlasLoader] Transition tiles: {deferredCount} deferred, {alreadyTiles} already mapped tiles";

    internal static string MappedCountsMessage(int created, int skipped) =>
        $"[CompiledAtlasLoader] Created {created} tiles from atlas_mapping, skipped {skipped} existing";

    internal static string NullRowMessage(string sourceId, string coordKey) =>
        $"[CompiledAtlasLoader] atlas_mapping source \"{sourceId}\", key \"{coordKey}\" is null; " +
        "no tile was created for it";

    internal static string RefusedTileMessage(string sourceId, string coordKey, Vector2I atlasCoords, Vector2I size) =>
        $"[CompiledAtlasLoader] Godot created no tile at {atlasCoords} size {size} " +
        $"for atlas_mapping source \"{sourceId}\", key \"{coordKey}\"";
}
