using CardCleaner.Tests.TestUtilities;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh.MeshTerrain;

/// <summary>
/// Pins the terrain that mesh generation produces for the fixed-seed factory path with cards
/// (background WFC plus mesh foreground WFC). A refactor of the WFC front door
/// must reproduce this fingerprint exactly. The golden value was recorded on master 857068e and
/// again in #719, when raised rocks, hedges, bushes and mounds began to block movement and Grass3 became walkable.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MeshTerrainFingerprintTest
{
    private const string FactoryGolden = "075c519b1950260aaa814c9af373b3c46e6310e46eeed243cf30fe2af5e6eb06";

    [TestCase]
    public static void FactoryPathWithCardsMatchesMasterFingerprint()
    {
        var generator = TerrainGeneratorFactory.Create(
            TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())),
            MeshMapGeneratorFixture.DefaultBiomes(),
            CompiledTransitionPairs.Load(),
            new WfcMapGenerator.Factory());
        var cards = MeshMapGeneratorFixture.TerrainCards();
        var mesh = generator.GenerateWithSampler(
            3, TerrainGeneratorFactory.CardSampler(cards, 4242), 4242, relaxationIterations: 8);

        var backgroundTiles = mesh.Quads
            .Select(quad => quad.BackgroundTileId)
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct()
            .Count();
        // ASSUMPTION: a real two-pass run on seed 4242 has at least two background tiles; the fallback writes one.
        AssertThat(backgroundTiles).IsGreater(1);
        // ASSUMPTION: a real run puts at least one auto-tile on a vertex; the fallback leaves every foreground empty.
        AssertBool(mesh.Vertices.Any(vertex => !string.IsNullOrEmpty(vertex.ForegroundTileId))).IsTrue();

        var hash = Fingerprint(mesh);
        GD.Print($"[MeshTerrainFingerprint] factory seed 4242 hash {hash}");
        AssertString(hash).IsEqual(FactoryGolden);
    }

    private static string Fingerprint(IrregularMeshNs.IrregularMesh mesh)
    {
        var text = new StringBuilder();
        text.Append(FormattableString.Invariant($"v{mesh.Vertices.Count};q{mesh.Quads.Count}\n"));
        for (var index = 0; index < mesh.Vertices.Count; index++)
        {
            var vertex = mesh.Vertices[index];
            text.Append(FormattableString.Invariant(
                $"{index}:{vertex.TerrainType}:{vertex.TileId ?? "-"}:{vertex.ForegroundTileId ?? "-"}\n"));
        }

        for (var index = 0; index < mesh.Quads.Count; index++)
        {
            text.Append(FormattableString.Invariant($"q{index}:{mesh.Quads[index].BackgroundTileId ?? "-"}\n"));
        }

        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexString(digest).ToLowerInvariant();
    }
}
