using System;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Mocks;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneration;

/// <summary>
/// A grid map made from two fixed WFC solves. A row of text is one row of cells: '.' is sand, '#' is a cliff (solid,
/// simple terrain) and 'L' is a lake (solid auto-tile).
/// </summary>
internal static class GridMapJoinFixture
{
    public const string Sand = "sand";
    public const string Mud = "mud";
    public const string Moss = "moss";

    public static SimpleMapData Generate(ConnectivityRule rule, string[] background, string[] foreground)
    {
        var biomes = BiomeSet.From(new[] { Biome("hills", 0, TilePool.Empty) });
        return Generate(biomes, _ => 0, rule, background, foreground);
    }

    /// <summary>
    /// A map whose left half is one biome and whose right half is another, each with its own passable list, and with
    /// connectivity on.
    /// </summary>
    public static SimpleMapData GenerateWestAndEast(
        TilePool west, TilePool east, string[] background, string[] foreground)
    {
        var biomes = BiomeSet.From(new[] { Biome("west", 0, west), Biome("east", 1, east) });
        var half = background[0].Length / 2;
        return Generate(biomes, x => x < half ? 0 : 1, ConnectivityRule.On, background, foreground);
    }

    private static SimpleMapData Generate(
        BiomeSet biomes, Func<int, int> biomeOfColumn, ConnectivityRule rule, string[] background,
        string[] foreground)
    {
        var size = new Vector2I(background[0].Length, background.Length);
        var wfc = Substitute.For<IWfcMapGenerator>();
        wfc.EnableConnectivity = rule == ConnectivityRule.On;
        wfc.GenerateMultiBiome(null!, null!, default, default)
            .ReturnsForAnyArgs(Solved(size, background), Solved(size, foreground));
        var provider = BiomeMaps.Create(biomes, (cell, _) => Signature(biomeOfColumn(cell.X)), size);

        return GridTerrainPhase.CreatePipeline(RandomSources.Create(5), provider, Catalog(), wfc, biomes)
            .GenerateTerrain(size);
    }

    public static int CountOf(string[,] tileIds, string tileId) => tileIds.Cast<string>().Count(id => id == tileId);

    private static BiomeDefinition Biome(string id, int element, TilePool passable) =>
        new(id, Signature(element), passable, TilePool.Empty);

    private static CardSignature Signature(int element)
    {
        var elements = new float[8];
        elements[element] = 1f;
        return new CardSignature(elements);
    }

    private static TileCatalogData Catalog()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition("sand", "Sand", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition(Mud, "Mud", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition(Moss, "Moss", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition("cliff", "Cliff", TilePassability.Solid, Vector2I.Zero));
        var autoTile = new TileDefinitionOptions { AutoTileVariants = new Vector2I?[16] };
        registry.RegisterTile(new TileDefinition("lake", "Lake", TilePassability.Solid, Vector2I.Zero, autoTile));
        return registry.ToCatalogData();
    }

    private static WfcGenerationResult Solved(Vector2I size, string[] rows)
    {
        var tiles = new string[size.Y, size.X];
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            tiles[y, x] = rows[y][x] switch { '#' => "cliff", 'L' => "lake", _ => Sand };
        return WfcGenerationResult.Succeeded(size, tiles, new string[size.Y, size.X], 1);
    }
}
