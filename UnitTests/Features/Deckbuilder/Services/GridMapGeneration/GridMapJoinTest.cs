using System.Collections.Generic;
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
/// The grid map's merged terrain with the generator's connectivity rule on and off. The two WFC solves are fixed
/// results, so the merged map has a known wall. A row of text is one row of cells: '.' is sand, '#' is a cliff
/// (solid, simple terrain) and 'L' is a lake (solid auto-tile).
/// </summary>
[TestSuite]
public class GridMapJoinTest
{
    private const string Sand = "sand";

    [TestCase]
    public static void ABackgroundWallThatSplitsTheMapIsOpenedWhenConnectivityIsOn()
    {
        var map = Generate(
            connectivity: true,
            background: new[] { "..#..", "..#..", "..#.." },
            foreground: new[] { ".....", ".....", "....." });

        AssertThat(CountOf(map.TileIds, "cliff")).IsEqual(2);
        AssertThat(map.PassableTiles.Count).IsEqual(13);
        AssertThat(IsOneArea(map)).IsTrue();
    }

    [TestCase]
    public static void AForegroundWallThatSplitsTheMapIsOpenedInEveryLayer()
    {
        var map = Generate(
            connectivity: true,
            background: new[] { ".....", ".....", "....." },
            foreground: new[] { "..L..", "..L..", "..L.." });

        var opened = Enumerable.Range(0, 3).Single(y => map.TileIds[y, 2] == Sand);
        AssertThat(CountOf(map.TileIds, "lake")).IsEqual(2);
        AssertThat(map.BackgroundLayer![opened, 2]).IsEqual(Sand);
        AssertThat(map.ForegroundLayer![opened, 2]).IsEqual("");
        AssertThat(IsOneArea(map)).IsTrue();
    }

    [TestCase]
    public static void ASplitMapStaysSplitWhenConnectivityIsOff()
    {
        var map = Generate(
            connectivity: false,
            background: new[] { "..#..", "..#..", "..#.." },
            foreground: new[] { ".....", ".....", "....." });

        AssertThat(CountOf(map.TileIds, "cliff")).IsEqual(3);
        AssertThat(map.PassableTiles.Count).IsEqual(12);
        AssertThat(IsOneArea(map)).IsFalse();
    }

    [TestCase]
    public static void AMapThatIsAlreadyOneAreaIsLeftAsItIs()
    {
        var map = Generate(
            connectivity: true,
            background: new[] { "..#..", "..#..", "....." },
            foreground: new[] { ".....", ".....", "....." });

        AssertThat(CountOf(map.TileIds, "cliff")).IsEqual(2);
        AssertThat(map.PassableTiles.Count).IsEqual(13);
    }

    [TestCase]
    public static void TheSameSolvesGiveTheSameMapEveryTime()
    {
        string[] background = { "..#.#", "#.#..", "..#.#", "##..." };
        string[] foreground = { ".....", ".L...", ".....", "....." };

        var first = Generate(true, background, foreground);
        var second = Generate(true, background, foreground);

        AssertThat(first.TileIds.Cast<string>().SequenceEqual(second.TileIds.Cast<string>())).IsTrue();
        AssertThat(first.PassableTiles.SequenceEqual(second.PassableTiles)).IsTrue();
        AssertThat(IsOneArea(first)).IsTrue();
    }

    private static SimpleMapData Generate(bool connectivity, string[] background, string[] foreground)
    {
        var size = new Vector2I(background[0].Length, background.Length);
        var wfc = Substitute.For<IWfcMapGenerator>();
        wfc.EnableConnectivity = connectivity;
        wfc.GenerateMultiBiome(null!, null!, default, default)
            .ReturnsForAnyArgs(Solved(size, background), Solved(size, foreground));
        var biomes = BiomeSet.From(new[] { Biome() });
        var provider = BiomeMaps.Create(biomes, (_, _) => Signature(), size);
        var rng = RandomSources.Create(5);

        return GridTerrainPhase.CreatePipeline(rng, provider, Catalog(), wfc, biomes).GenerateTerrain(size);
    }

    private static int CountOf(string[,] tileIds, string tileId) => tileIds.Cast<string>().Count(id => id == tileId);

    /// <summary>Whether the passable cells of a map are one 4-connected area.</summary>
    private static bool IsOneArea(SimpleMapData map)
    {
        var passable = new HashSet<Vector2I>(map.PassableTiles);
        var seen = new HashSet<Vector2I> { passable.First() };
        var pending = new Stack<Vector2I>(seen);
        Vector2I[] steps = { Vector2I.Right, Vector2I.Left, Vector2I.Down, Vector2I.Up };
        while (pending.Count > 0)
        {
            var cell = pending.Pop();
            foreach (var step in steps)
            {
                if (passable.Contains(cell + step) && seen.Add(cell + step))
                    pending.Push(cell + step);
            }
        }

        return seen.Count == passable.Count;
    }

    private static CardSignature Signature()
    {
        var elements = new float[8];
        elements[0] = 1f;
        return new CardSignature(elements);
    }

    private static BiomeDefinition Biome() => new("hills", Signature(), TilePool.Empty, TilePool.Empty);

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
