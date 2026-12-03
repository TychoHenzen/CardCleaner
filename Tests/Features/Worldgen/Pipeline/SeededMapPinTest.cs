using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Pipeline;

/// <summary>Pins the maps the grid and the irregular generator make from one fixed seed and the terrain cards, as
/// hashes of terrain, start and enemies. Both were recorded on the generators of master 110f01b8, before the two map
/// pipelines were unified (#485), and every later change has to reproduce them.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SeededMapPinTest
{
    private const string GridPin = "d6484be9d6c2918dd93892f694db89978a154419c0e639daac068f5ea42a1756";
    private const string MeshPin = "2f75d5bc4110f252925336e5be1f0333340f5d49b6506e3b5098674bec356d0e";

    [TestCase(Timeout = 120000)]
    public static async Task TheGridMapOfAFixedSeedIsUnchanged()
    {
        var tiles = TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource()));
        var generator = MapPipeline.GeneratorFor(new GridTerrainPhase(
            tiles,
            MeshMapGeneratorFixture.DefaultBiomes(),
            CompiledTransitionPairs.Load(),
            new WfcMapGenerator.Factory()));

        var generated = await generator.GenerateAsync(Config(new Vector2I(16, 12)));
        var hash = Hash(Describe((SimpleMapData)((SimpleGeneratedMap)generated).RawMapData));

        GD.Print($"[SeededMapPin] grid {hash}");
        AssertString(hash).IsEqual(GridPin);
    }

    [TestCase(Timeout = 120000)]
    public static async Task TheIrregularMapOfAFixedSeedIsUnchanged()
    {
        var generated = await MeshMapGeneratorFixture.Create(6).GenerateAsync(Config(default));
        var hash = Hash(Describe((IMeshGeneratedMap)generated));

        GD.Print($"[SeededMapPin] mesh {hash}");
        AssertString(hash).IsEqual(MeshPin);
    }

    private static MapGenerationConfig Config(Vector2I size) =>
        new() { Size = size, Seed = 4242, MapSeeds = MeshMapGeneratorFixture.TerrainCards() };

    private static string Describe(SimpleMapData map) => string.Join(
        "\n",
        Cell(map.PlayerStart),
        string.Join(";", map.EnemyPositions.Select(Cell)),
        Layer(map.TileIds),
        Layer(map.BackgroundLayer!),
        Layer(map.ForegroundLayer!),
        Layer(map.BiomeMap!));

    private static string Describe(IMeshGeneratedMap map) => string.Join(
        "\n",
        FormattableString.Invariant($"{map.MeshMapData.PlayerStartCell}"),
        string.Join(";", map.MeshMapData.EnemySpawnCells.Select(cell => FormattableString.Invariant($"{cell}"))),
        string.Join(",", map.RawMesh.Vertices.Select(vertex => FormattableString.Invariant(
            $"{vertex.TerrainType}:{vertex.TileId}:{vertex.ForegroundTileId}"))));

    private static string Cell(Vector2I cell) => FormattableString.Invariant($"{cell.X},{cell.Y}");

    private static string Layer(string[,] grid) => string.Join(",", grid.Cast<string>());

    private static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
