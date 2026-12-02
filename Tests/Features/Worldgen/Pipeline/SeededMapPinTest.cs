using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Pipeline;

/// <summary>
/// Pins the grid map and the irregular map of one fixed seed. Both hashes were recorded from the two separate
/// generators before #485 unified them, so a change to either map form's output fails here.
/// </summary>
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
        var generator = new GridMapGenerator(
            tiles,
            MeshMapGeneratorFixture.DefaultBiomes(),
            CompiledTransitionPairs.Load(),
            new WfcMapGenerator.Factory());

        var generated = await generator.GenerateAsync(Config(new Vector2I(16, 12)));
        var map = (SimpleMapData)((SimpleGeneratedMap)generated).RawMapData;
        var text = string.Join(
            "\n",
            Cell(map.PlayerStart),
            string.Join(";", map.EnemyPositions.Select(Cell)),
            Flatten(map.TileIds),
            Flatten(map.BackgroundLayer!),
            Flatten(map.ForegroundLayer!),
            Flatten(map.BiomeMap!));

        var hash = Hash(text);
        GD.Print($"[SeededMapPin] grid {hash}");
        AssertString(hash).IsEqual(GridPin);
    }

    [TestCase(Timeout = 120000)]
    public static async Task TheIrregularMapOfAFixedSeedIsUnchanged()
    {
        var map = (IMeshGeneratedMap)await MeshMapGeneratorFixture.Create(6).GenerateAsync(Config(default));
        var text = string.Join(
            "\n",
            FormattableString.Invariant($"{map.MeshMapData.PlayerStartCell}"),
            string.Join(";", map.MeshMapData.EnemySpawnCells.Select(cell => FormattableString.Invariant($"{cell}"))),
            string.Join(",", map.RawMesh.Vertices.Select(vertex => FormattableString.Invariant(
                $"{vertex.TerrainType}:{vertex.TileId}:{vertex.ForegroundTileId}"))));

        var hash = Hash(text);
        GD.Print($"[SeededMapPin] mesh {hash}");
        AssertString(hash).IsEqual(MeshPin);
    }

    private static MapGenerationConfig Config(Vector2I size) =>
        new() { Size = size, Seed = 4242, MapSeeds = MeshMapGeneratorFixture.TerrainCards() };

    private static string Cell(Vector2I cell) => FormattableString.Invariant($"{cell.X},{cell.Y}");

    private static string Flatten(string[,] grid) => string.Join(",", grid.Cast<string>());

    private static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
