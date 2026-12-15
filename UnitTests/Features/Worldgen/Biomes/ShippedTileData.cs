using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The tile data the game ships, read from the project folder without the engine.
/// </summary>
internal static class ShippedTileData
{
    private static readonly Lazy<IAssetPaths> LazyPaths = new(() => new TempAssetPaths(ProjectFolder()));

    /// <summary>Maps res:// onto the project folder.</summary>
    internal static IAssetPaths Paths => LazyPaths.Value;

    /// <summary>
    /// The ids of the tiles the game loads: the Tiled catalog while <c>Data/Tiled/tileset.tmx</c> exists, else
    /// tiles.json.
    /// </summary>
    internal static HashSet<string> LoadedTileIds() => LoadedTiles().Select(tile => tile.Id).ToHashSet();

    /// <summary>The tiles the game loads, from the same catalog as <see cref="LoadedTileIds"/>.</summary>
    internal static IReadOnlyList<TileDefinition> LoadedTiles() => TileDataLoader.LoadTileRegistry(Paths).Tiles;

    private static string ProjectFolder([CallerFilePath] string thisFile = "")
    {
        // This file is UnitTests/Features/Worldgen/Biomes/ShippedTileData.cs, four folders below the project root.
        var folder = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "..", ".."));
        if (!File.Exists(Path.Combine(folder, "project.godot")))
            throw new InvalidOperationException($"No project.godot in {folder}");

        return folder;
    }
}
