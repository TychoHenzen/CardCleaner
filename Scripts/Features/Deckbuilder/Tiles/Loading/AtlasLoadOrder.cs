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
        Func<string?, TTiles?> findCached,
        Action<string?, TTiles> store,
        Func<string?, AtlasMapping.AtlasMappingData?> loadMapping,
        Func<string, TTexture?> loadResource,
        Func<string, TTexture?> loadFile,
        Func<AtlasMapping.AtlasMappingData, TTexture, TTiles> build,
        Action<TTiles> afterStore)
        where TTexture : class
        where TTiles : class
    {
        if (findCached(mappingPath) is { } cached)
        {
            ILog.Print("[CompiledAtlasLoader] Returning cached TileSet");
            return cached;
        }

        var mapping = loadMapping(mappingPath);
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
            var texture = loadResource(mapping.Atlas.Path) ?? loadFile(mapping.Atlas.Path);
            if (texture == null)
            {
                ILog.Print($"[CompiledAtlasLoader] FAILED: All load methods failed for: {mapping.Atlas.Path}");
                return null;
            }

            var tiles = build(mapping, texture);
            store(mappingPath, tiles);
            afterStore(tiles);
            return tiles;
        }
        catch (Exception ex)
        {
            ILog.Print($"[CompiledAtlasLoader] Error creating TileSet: {ex.Message}");
            return null;
        }
    }
}
