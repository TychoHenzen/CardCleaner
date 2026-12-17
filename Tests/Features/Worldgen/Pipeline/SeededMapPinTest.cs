using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.Features.Worldgen.Support;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Pipeline;

/// <summary>Pins the maps the grid and the irregular generator make from one fixed seed and the terrain cards, as
/// hashes of terrain, start and enemies. Both were recorded on the generators of master 110f01b8, before the two map
/// pipelines were unified (#485), and every later change has to reproduce them. The exceptions are the grid hash in
/// #710, recorded again when the biome lists began to steer the grid map's two layers, in #712, when tundra and
/// water got grounds of their own, in #711, when forest and mountains began to draw grounds of their own, in #713, when
/// swamp and magical got grounds of their own, in #714, when cave and volcanic did, in #719, when raised rocks,
/// hedges, bushes and mounds began to block movement and Grass3 became walkable, and in #727, when the card gradient
/// stopped giving most places a blank signature. The mesh hash moved only in #719.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class SeededMapPinTest
{
    private const string GridPin = "73ba436d61fd93f5caa0a21a60edc2610a7f16db77c17bbf58cc71ef61e6825f";
    private const string MeshPin = "3a6846138694e0834f014e70d55fad1b6b38841d2f00362238a5912e569b01b8";

    [TestCase(Timeout = 120000)]
    public static async Task TheGridMapOfAFixedSeedIsUnchanged()
    {
        var generated = await GameGridMapGenerator.Create().GenerateAsync(Config(new Vector2I(16, 12)));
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
