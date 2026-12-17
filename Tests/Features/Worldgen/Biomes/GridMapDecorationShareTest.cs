using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The share of cells that the grid map's top layer decorates with grass tufts, hedges, mounds and stones stays what
/// the owner chose when the catalog gains ground tiles (#733). Each map is the one the session makes from the two
/// fixed seed cards of GridMapGoldenTest, and the tests count the cells whose top layer holds a tile. A Daily suite:
/// each case generates a full session-sized map, about 11 s each.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Daily")]
public class GridMapDecorationShareTest
{
    // 289 of the map's 2601 cells carry a decoration on master 5168c074, the amount each biome has in the game today
    // that the owner chose to keep. The range is that count plus or minus 3 percentage points of the map.
    private const int MostlyUndecorated = 211;
    private const int AsDecoratedAsToday = 367;
    private const float ThreePercentagePoints = 0.03f;

    // Ten more grounds of no biome thin the recorded map by 2.6 points when the odds of no decoration are not held,
    // which a limit of three points would let through, so this case allows two.
    private const float TwoPercentagePoints = 0.02f;

    private const string TemplateGround = "base_grass7";

    private static readonly Lazy<TileCatalogData> Catalog =
        new(() => TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())));

    private static float? _todaysShare;

    [TestCase(Timeout = 300000)]
    public static async Task TheRecordedMapDecoratesTodaysShareOfItsCells()
    {
        var decorated = Decorated(await GenerateAsync(Catalog.Value));

        AssertThat(decorated).IsBetween(MostlyUndecorated, AsDecoratedAsToday);
    }

    [TestCase(Timeout = 300000)]
    public static async Task TenMoreGroundsOfNoBiomeLeaveTheDecoratedShareWhereItWas()
    {
        var before = await TodaysShareAsync();
        var after = Share(await GenerateAsync(WithExtraGrounds(Catalog.Value, 10, restrictedTo: null)));

        AssertFloat(after).IsEqualApprox(before, TwoPercentagePoints);
    }

    [TestCase(Timeout = 300000)]
    public static async Task TenMoreGroundsOfThePlainsLeaveTheDecoratedShareWhereItWas()
    {
        var before = await TodaysShareAsync();
        var after = Share(await GenerateAsync(WithExtraGrounds(Catalog.Value, 10, restrictedTo: "plains")));

        AssertFloat(after).IsEqualApprox(before, ThreePercentagePoints);
    }

    private static async Task<float> TodaysShareAsync() =>
        _todaysShare ??= Share(await GenerateAsync(Catalog.Value));

    /// <summary>The catalog with <paramref name="count"/> more ground tiles: copies of one ground, new ids.</summary>
    private static TileCatalogData WithExtraGrounds(TileCatalogData catalog, int count, string? restrictedTo)
    {
        var template = catalog.GetTile(TemplateGround)!;
        var options = new TileDefinitionOptions
        {
            SourceId = template.SourceId,
            Layer = template.Layer,
            AllowedBiomes = restrictedTo == null ? null : new HashSet<string> { restrictedTo },
            IsGapTile = template.IsGapTile,
            Probability = template.Probability
        };
        var extras = Enumerable.Range(0, count).Select(i => new TileDefinition(
            $"extra_ground_{i}", $"Extra ground {i}", template.Passability, template.AtlasCoords, options));

        return new TileCatalogData(catalog.GetAllTiles().Concat(extras), catalog.GetAllVariationGroups());
    }

    // The map the session makes from the two fixed cards, through the grid form's pipeline generator.
    private static async Task<SimpleMapData> GenerateAsync(TileCatalogData tiles)
    {
        var biomeRegistry = new BiomeRegistry();
        biomeRegistry.RegisterDefaultBiomes(new GodotAssetPaths());
        var generator = MapPipeline.GeneratorFor(new GridTerrainPhase(
            tiles, biomeRegistry.ToBiomeSet(), CompiledTransitionPairs.Load(), new WfcMapGenerator.Factory()));
        var seeds = new[]
        {
            new CardSignature(new[] { 0.2f, -0.1f, 0f, 0f, 0f, 0f, 0f, 0f }),
            new CardSignature(new[] { -0.5f, 0.4f, 0.3f, 0f, -0.2f, 0f, 0.6f, 0f })
        };

        var generated = await generator.GenerateAsync(new MapGenerationConfig
        {
            Size = MapSeeding.CalculateMapSize(seeds[0]),
            Seed = MapSeeding.ComputeSeedFromCards(seeds),
            MapSeeds = seeds
        });

        return (SimpleMapData)((SimpleGeneratedMap)generated).RawMapData;
    }

    private static int Decorated(SimpleMapData map) =>
        map.ForegroundLayer!.Cast<string>().Count(tileId => !string.IsNullOrEmpty(tileId));

    private static float Share(SimpleMapData map) => Decorated(map) / (float)(map.Size.X * map.Size.Y);
}
