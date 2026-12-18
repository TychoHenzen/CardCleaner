using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// The order the compiled atlas loader tries things in: a cached build first, then the mapping, then the atlas
/// texture (the engine resource, then the file on disk), then the build, which is cached. Each lookup arrives as a
/// function, so this class names no engine type and the loader keeps only the engine calls.
/// </summary>
internal static class AtlasLoadOrder
{
    /// <summary>
    /// The built tiles for the mapping, or null when the mapping, its atlas or its texture is missing or the build
    /// throws. A failed load caches nothing.
    /// </summary>
    internal static TTiles? Load<TTexture, TTiles>(
        string? mappingPath,
        AtlasLookups<TTexture, TTiles> lookups,
        Func<AtlasMapping.AtlasMappingData, TTexture, TTiles> build)
        where TTexture : class
        where TTiles : class
    {
        if (lookups.FindCached(mappingPath) is { } cached)
        {
            ILog.Print("[CompiledAtlasLoader] Returning cached TileSet");
            return cached;
        }

        var mapping = lookups.LoadMapping(mappingPath);
        if (mapping?.Atlas == null)
        {
            ILog.Print($"[CompiledAtlasLoader] FAILED: mapping={mapping != null}, atlas={mapping?.Atlas != null}");
            return null;
        }

        ILog.Print(
            $"[CompiledAtlasLoader] Atlas info: path={mapping.Atlas.Path}, " +
            $"size={mapping.Atlas.Width}x{mapping.Atlas.Height}, " +
            $"tileSize={mapping.Atlas.TileSize}");

        try
        {
            var texture = lookups.LoadResource(mapping.Atlas.Path) ?? lookups.LoadFile(mapping.Atlas.Path);
            if (texture == null)
            {
                ILog.Print($"[CompiledAtlasLoader] FAILED: All load methods failed for: {mapping.Atlas.Path}");
                return null;
            }

            var tiles = build(mapping, texture);
            lookups.Store(mappingPath, tiles);
            return tiles;
        }
        catch (Exception ex)
        {
            ILog.Print($"[CompiledAtlasLoader] Error creating TileSet: {ex.Message}");
            return null;
        }
    }
}
