using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

internal static class CompiledAtlasTileSetBuilder
{
    private const string DefaultTransitionMapPath = "res://Data/CompiledAtlas/transition_map.json";

    /// <summary>
    /// The tile set with the mapped tiles created and the transition tiles deferred until a cell first shows one.
    /// </summary>
    internal static CompiledAtlasTiles Build(
        AtlasMapping.AtlasMappingData mapping,
        Texture2D atlasTexture,
        JsonSerializerOptions jsonOptions)
    {
        var atlasInfo = mapping.Atlas!;
        var tileSet = new TileSet
        {
            TileSize = new Vector2I(atlasInfo.TileSize, atlasInfo.TileSize)
        };
        var atlasSource = new TileSetAtlasSource
        {
            Texture = atlasTexture,
            TextureRegionSize = tileSet.TileSize,
            UseTexturePadding = false
        };

        CreateMappedTiles(atlasSource, mapping.Sources);

        var deferred = CollectTransitionMapTiles(atlasSource, jsonOptions);
        ILog.Print(AtlasTilePlan.DeferredMessage(deferred.Count));

        tileSet.AddSource(atlasSource, CompiledAtlasTiles.SourceId);
        return new CompiledAtlasTiles(tileSet, atlasSource, DeferredTileSets.Create(deferred));
    }

    private static void CreateMappedTiles(
        TileSetAtlasSource atlasSource,
        Dictionary<string, Dictionary<string, AtlasMapping.TileAtlasRect>>? sources)
    {
        var tilesCreated = 0;
        var tilesSkipped = 0;

        foreach (var (sourceId, coordMappings) in sources ?? [])
        foreach (var (coordKey, rect) in coordMappings)
        {
            // ASSUMPTION: a JSON null row reaches here as a null rect although the mapping's type says it cannot, so
            // it is skipped with a warning and the rest of the atlas still loads.
            if (rect is null)
            {
                ILog.Warning(AtlasTilePlan.NullRowMessage(sourceId, coordKey));
                continue;
            }

            if (atlasSource.HasTile(new Vector2I(rect.X, rect.Y)))
            {
                tilesSkipped++;
                continue;
            }

            if (TryCreateTile(atlasSource, rect))
            {
                tilesCreated++;
                continue;
            }

            ILog.Warning(AtlasTilePlan.RefusedTileMessage(
                sourceId, coordKey, new Vector2I(rect.X, rect.Y), new Vector2I(rect.W, rect.H)));
        }

        ILog.Print(AtlasTilePlan.MappedCountsMessage(tilesCreated, tilesSkipped));
    }

    // Godot refuses a tile outside the texture or over another one by printing its own error and returning, with no
    // exception, so only HasTile tells whether the tile now exists.
    private static bool TryCreateTile(TileSetAtlasSource atlasSource, AtlasMapping.TileAtlasRect rect)
    {
        var atlasCoords = new Vector2I(rect.X, rect.Y);
        atlasSource.CreateTile(atlasCoords, new Vector2I(rect.W, rect.H));
        return atlasSource.HasTile(atlasCoords);
    }

    // The in-bounds transition-map coordinates that hold no tile yet. None is created here.
    private static HashSet<Vector2I> CollectTransitionMapTiles(
        TileSetAtlasSource atlasSource,
        JsonSerializerOptions jsonOptions)
    {
        var absolutePath = ProjectSettings.GlobalizePath(DefaultTransitionMapPath);
        if (!File.Exists(absolutePath))
        {
            ILog.Print($"[CompiledAtlasLoader] Transition map not found: {absolutePath}");
            return [];
        }

        var read = TransitionMapReader.Read(() => File.ReadAllText(absolutePath), jsonOptions);
        var texture = atlasSource.Texture;
        if (read.Coordinates == null || texture == null)
        {
            if (read.Message != null)
                ILog.Print(read.Message);
            return [];
        }

        var (deferred, alreadyTiles) = AtlasTilePlan.Defer(
            read.Coordinates,
            atlasSource.HasTile,
            atlasSource.TextureRegionSize,
            new Vector2I(texture.GetWidth(), texture.GetHeight()));
        ILog.Print(AtlasTilePlan.TransitionCountsMessage(deferred.Count, alreadyTiles));
        return deferred;
    }
}
