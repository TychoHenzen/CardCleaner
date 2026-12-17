using CardCleaner.Tests.TestUtilities;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Services.Session;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Services.GridMapGeneratorScenarios;

/// <summary>
/// The grid map a session generates for two fixed seed cards: tile ids, player start and enemy cells must equal the
/// map recorded in GridMapGolden.txt. The file was recorded from master ab82cbc, through the session's default
/// generator, before the grid generator moved behind IMapGenerator (#284); the test now generates through the
/// grid form's pipeline generator with the seed and size the session derives from the cards. Its start and enemies
/// lines were recorded again in #256, when MapPopulation began placing them, and the whole file in #710, when the
/// biome lists began to steer both solve phases, and again in #712, when tundra and water got grounds of their own,
/// in #711, when forest and mountains began to draw grounds of their own, in #713, when swamp and magical got grounds
/// of their own, in #714, when cave and volcanic did, and in #727, when the card gradient stopped giving most places a
/// blank signature; the tile rows had not moved between ab82cbc and #710.
/// To record it again, run this suite with CARDCLEANER_RECORD_GRID_GOLDEN=1; never edit the file by hand.
/// A Daily suite: the one case is a full WFC solve of a session-sized map, about 11 s, and a smaller map would no
/// longer be the map a session makes. It runs once a day on master, and a red daily run fails every pull request.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Daily")]
public class GridMapGoldenTest
{
    private const string FixturePath =
        "res://Tests/Features/Deckbuilder/Services/GridMapGeneratorScenarios/GridMapGolden.txt";
    private const string RecordSwitch = "CARDCLEANER_RECORD_GRID_GOLDEN";

    [TestCase(Timeout = 120000)]
    public static async Task GridMapForFixedCardsMatchesTheRecordedMap()
    {
        var actual = await GenerateAsync(MapCards());
        var path = ProjectSettings.GlobalizePath(FixturePath);

        if (System.Environment.GetEnvironmentVariable(RecordSwitch) == "1")
        {
            // Record only a map that a second generation reproduces.
            AssertThat(await GenerateAsync(MapCards())).IsEqual(actual);
            File.WriteAllText(path, actual);
        }

        AssertThat(actual).IsEqual(File.ReadAllText(path).Replace("\r\n", "\n"));
    }

    private static List<CardSignature> MapCards() => new()
    {
        new CardSignature(new[] { 0.2f, -0.1f, 0f, 0f, 0f, 0f, 0f, 0f }),
        new CardSignature(new[] { -0.5f, 0.4f, 0.3f, 0f, -0.2f, 0f, 0.6f, 0f })
    };

    // Generates through the grid form's pipeline generator, with the seed and size the session derives.
    private static async Task<string> GenerateAsync(List<CardSignature> cards)
    {
        var tiles = TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource()));
        var biomeRegistry = new BiomeRegistry();
        biomeRegistry.RegisterDefaultBiomes(new GodotAssetPaths());
        var generator = MapPipeline.GeneratorFor(new GridTerrainPhase(
            tiles, biomeRegistry.ToBiomeSet(), CompiledTransitionPairs.Load(), new WfcMapGenerator.Factory()));
        var seeds = cards.ToArray();

        var generated = await generator.GenerateAsync(new MapGenerationConfig
        {
            Size = MapSeeding.CalculateMapSize(seeds[0]),
            Seed = MapSeeding.ComputeSeedFromCards(seeds),
            MapSeeds = seeds
        });

        return Describe((SimpleMapData)((SimpleGeneratedMap)generated).RawMapData);
    }

    private static string Describe(SimpleMapData map)
    {
        var text = new StringBuilder();
        text.Append("size ").Append(map.Size.X).Append('x').Append(map.Size.Y).Append('\n');
        text.Append("start ").Append(Cell(map.PlayerStart)).Append('\n');
        text.Append("enemies ").Append(string.Join(";", map.EnemyPositions.ConvertAll(Cell))).Append('\n');
        for (var y = 0; y < map.Size.Y; y++)
        {
            var row = new string[map.Size.X];
            for (var x = 0; x < map.Size.X; x++)
                row[x] = map.TileIds[y, x] ?? "-";
            text.Append(string.Join(",", row)).Append('\n');
        }

        return text.ToString();
    }

    private static string Cell(Vector2I cell) => $"{cell.X},{cell.Y}";
}
