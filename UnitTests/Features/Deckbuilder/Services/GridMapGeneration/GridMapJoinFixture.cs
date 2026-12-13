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

/// <summary>Whether the generator's connectivity rule is switched on.</summary>
internal enum ConnectivityRule
{
    On,
    Off
}

/// <summary>
/// A grid map made from two fixed WFC solves. A row of text is one row of cells: '.' is sand, '#' is a cliff (solid,
/// simple terrain) and 'L' is a lake (solid auto-tile).
/// </summary>
internal static class GridMapJoinFixture
{
    public const string Sand = "sand";

    public static SimpleMapData Generate(ConnectivityRule rule, string[] background, string[] foreground)
    {
        var size = new Vector2I(background[0].Length, background.Length);
        var wfc = Substitute.For<IWfcMapGenerator>();
        wfc.EnableConnectivity = rule == ConnectivityRule.On;
        wfc.GenerateMultiBiome(null!, null!, default, default)
            .ReturnsForAnyArgs(Solved(size, background), Solved(size, foreground));
        var biomes = BiomeSet.From(new[] { new BiomeDefinition("hills", Signature(), TilePool.Empty, TilePool.Empty) });
        var provider = BiomeMaps.Create(biomes, (_, _) => Signature(), size);

        return GridTerrainPhase.CreatePipeline(RandomSources.Create(5), provider, Catalog(), wfc, biomes)
            .GenerateTerrain(size);
    }

    public static int CountOf(string[,] tileIds, string tileId) => tileIds.Cast<string>().Count(id => id == tileId);

    private static CardSignature Signature()
    {
        var elements = new float[8];
        elements[0] = 1f;
        return new CardSignature(elements);
    }

    private static TileCatalogData Catalog()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition("sand", "Sand", TilePassability.Passable, Vector2I.Zero));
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
