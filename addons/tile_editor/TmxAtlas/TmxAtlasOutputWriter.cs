#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using Godot;
using static CardCleaner.Addons.TileEditor.TmxAtlasCompilerModels;

namespace CardCleaner.Addons.TileEditor;

internal sealed class TmxAtlasOutputWriter(string outputDirectory)
{
    private const string MappingFileName = "atlas_mapping.json";
    private const string TransitionMapFileName = "transition_map.json";

    private static readonly JsonSerializerOptions JsonWriteOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal AtlasSaveResult SaveAtlasImage(Image atlasImage, string atlasPath)
    {
        var absolutePath = ProjectSettings.GlobalizePath(atlasPath);
        var saveError = atlasImage.SavePng(absolutePath);
        return saveError == Error.Ok
            ? new AtlasSaveResult { Success = true }
            : new AtlasSaveResult
            {
                Success = false,
                Message = $"Failed to save atlas: {saveError}"
            };
    }

    /// <summary>
    /// Writes the mapping: <paramref name="mapping"/> holds each packed tile's cell by the full path of its tileset and
    /// then its x,y, and <paramref name="sourceIds"/> the source id of each tileset's full path
    /// (<see cref="TmxTilesetSourceIds"/>), which the written file keys each tileset's tiles by.
    /// </summary>
    internal AtlasSaveResult SaveAtlasMapping(
        Dictionary<string, Dictionary<string, TileAtlasRect>> mapping,
        IReadOnlyDictionary<string, int> sourceIds,
        Vector2I atlasSize,
        int tileSize,
        string atlasPath)
    {
        try
        {
            var sourcesMapping = CreateSourcesMapping(mapping, sourceIds);
            var data = new AtlasMappingData
            {
                Atlas = new AtlasInfo
                {
                    Path = atlasPath,
                    Width = atlasSize.X,
                    Height = atlasSize.Y,
                    TileSize = tileSize
                },
                Sources = sourcesMapping
            };
            var json = JsonSerializer.Serialize(data, JsonWriteOptions);
            var absolutePath = ProjectSettings.GlobalizePath($"{outputDirectory}/{MappingFileName}");
            File.WriteAllText(absolutePath, json);
            GD.Print($"[TmxAtlasCompiler] Saved mapping to {MappingFileName}");
            return new AtlasSaveResult { Success = true };
        }
        catch (Exception ex)
        {
            return new AtlasSaveResult
            {
                Success = false,
                Message = $"Error saving mapping: {ex.Message}"
            };
        }
    }

    internal AtlasSaveResult SaveTransitionMap(CompiledTransitionMap transitionMap)
    {
        try
        {
            var json = JsonSerializer.Serialize(transitionMap, JsonWriteOptions);
            var absolutePath = ProjectSettings.GlobalizePath($"{outputDirectory}/{TransitionMapFileName}");
            File.WriteAllText(absolutePath, json);
            GD.Print(
                $"[TmxAtlasCompiler] Saved transition map with "
                + $"{transitionMap.Transitions.Count} entries");
            return new AtlasSaveResult { Success = true };
        }
        catch (Exception ex)
        {
            return new AtlasSaveResult
            {
                Success = false,
                Message = $"Error saving transition map: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Files each tileset's tiles under the source id the game's loader gives that tileset's tiles, so that a tile's
    /// own source id and sheet coordinates find its cell, and two tilesets with a tile at the same coordinates keep
    /// both entries. A tileset that no map references has no source id to look it up by, so it gets no entry.
    /// </summary>
    private static Dictionary<string, Dictionary<string, TileAtlasRect>> CreateSourcesMapping(
        Dictionary<string, Dictionary<string, TileAtlasRect>> mapping,
        IReadOnlyDictionary<string, int> sourceIds)
    {
        var sourcesMapping = new Dictionary<string, Dictionary<string, TileAtlasRect>>();
        foreach (var (tsxPath, tileMapping) in mapping)
        {
            if (!sourceIds.TryGetValue(tsxPath, out var sourceId))
                continue;

            var key = sourceId.ToString(CultureInfo.InvariantCulture);
            if (!sourcesMapping.TryGetValue(key, out var targetMapping))
            {
                targetMapping = new Dictionary<string, TileAtlasRect>();
                sourcesMapping[key] = targetMapping;
            }

            foreach (var (coordKey, rect) in tileMapping)
                targetMapping[coordKey] = rect;
        }

        return sourcesMapping;
    }
}
#endif
