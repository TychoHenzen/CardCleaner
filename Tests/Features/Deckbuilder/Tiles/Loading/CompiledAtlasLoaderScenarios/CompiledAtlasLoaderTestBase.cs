using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading.CompiledAtlasLoaderScenarios;

/// <summary>
///     Shared atlas fixtures, constants and temporary file helpers for the CompiledAtlasLoader scenario suites.
/// </summary>
[RequireGodotRuntime]
public abstract class CompiledAtlasLoaderTestBase
{
    protected const string AtlasMappingPath = "res://Data/CompiledAtlas/atlas_mapping.json";
    protected const string TransitionMapPath = "res://Data/CompiledAtlas/transition_map.json";
    protected const string AtlasPngPath = "res://Data/CompiledAtlas/terrain_atlas.png";

    protected AtlasMapping.AtlasMappingData? _mapping;
    protected JsonDocument? _transitionDoc;
    protected Image? _atlasImage;
    protected readonly List<string> _temporaryPaths = new();
    private static Image? _cachedAtlasImage;

    [BeforeTest]
    public void Setup()
    {
        _mapping = CompiledAtlasLoader.LoadMapping();

        var transitionPath = ProjectSettings.GlobalizePath(TransitionMapPath);
        if (File.Exists(transitionPath))
        {
            var json = File.ReadAllText(transitionPath);
            _transitionDoc = JsonDocument.Parse(json);
        }

        var atlasPath = ProjectSettings.GlobalizePath(AtlasPngPath);
        if (File.Exists(atlasPath))
        {
            _cachedAtlasImage ??= Image.LoadFromFile(atlasPath);
            _atlasImage = _cachedAtlasImage;
        }
    }

    [AfterTest]
    public void Teardown()
    {
        _transitionDoc?.Dispose();

        foreach (var path in _temporaryPaths)
        {
            var absolutePath = ProjectSettings.GlobalizePath(path);
            if (File.Exists(absolutePath))
                File.Delete(absolutePath);
        }

        _temporaryPaths.Clear();
    }

    protected string CreateTemporaryPath(string extension)
    {
        var path = $"user://compiled-atlas-test-{Guid.NewGuid():N}{extension}";
        _temporaryPaths.Add(path);
        return path;
    }

    // A mapping for a square atlas of 16 px tiles; without sources it names no tile.
    protected static void WriteMapping(
        string mappingPath,
        string atlasPath,
        Dictionary<string, Dictionary<string, AtlasMapping.TileAtlasRect>>? sources = null,
        int atlasPixels = 16)
    {
        var mapping = new AtlasMapping.AtlasMappingData
        {
            Version = "test",
            Atlas = new AtlasMapping.AtlasInfo
            {
                Path = atlasPath,
                Width = atlasPixels,
                Height = atlasPixels,
                TileSize = 16
            },
            Sources = sources ?? new Dictionary<string, Dictionary<string, AtlasMapping.TileAtlasRect>>()
        };

        File.WriteAllText(
            ProjectSettings.GlobalizePath(mappingPath),
            JsonSerializer.Serialize(mapping));
    }
}
