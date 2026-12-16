using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Core.Randomness;
using Godot;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Worldgen.Wfc;

/// <summary>
/// Pins the grid map of one seed and two cards, built from one RNG as GridTerrainPhase and the shared placement
/// build it. A grid WFC refactor must keep GridGolden: since master 17e3c3f only placement changes have moved it, and
/// #710, which made the biome lists steer both layers, and #713, which added six grounds for swamp and magical to
/// the catalog. The pinned map holds only plains, water and cave cells and still moved: with those six grounds left
/// out of the catalog and the transition pairs it hashes to the value #710 recorded. Record it again only for a
/// change meant to move the grid map.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WfcGridFingerprintTest
{
    private const string GridGolden = "89b352687b8863c205b008bcbb077584a748ed1d28e86fd7afa11e71b4981481";
    private const ulong GridSeed = 4242;
    private static readonly Vector2I GridSize = new(16, 12);

    [TestCase]
    public static void DefaultSessionGridPathMatchesMasterFingerprint()
    {
        var tileRegistry = TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource());
        var biomeRegistry = new BiomeRegistry();
        biomeRegistry.RegisterDefaultBiomes(new GodotAssetPaths());
        var rng = RandomSources.Create(GridSeed);
        var gradient = Gradients.FromCards(MapCards(), rng);
        var biomeProvider = BiomeMaps.Create(biomeRegistry.ToBiomeSet(), gradient.GetSignatureAt, GridSize);
        var transitionPairs = GameTransitionResolver.Shared.GetAllTransitionPairs().ToList();
        var wfcGenerator = new WfcMapGenerator(
            new WfcAdjacencyRules(transitionPairs),
            TileCatalogData.From(tileRegistry));
        var generator = GridTerrainPhase.CreatePipeline(
            rng, biomeProvider, TileCatalogData.From(tileRegistry), wfcGenerator, biomeRegistry.ToBiomeSet(), gradient);

        // ASSUMPTION: the progress and cancellation profiler that GridTerrainPhase.Build installs
        // does not change the map, so the pin runs the pipeline with the default profiler.
        var map = generator.GeneratePopulated(GridSize, rng);

        // ASSUMPTION: the default biomes load in the test process, so the closest-biome lookup never
        // reaches the fallback biome, whose tile pools are empty because no ITileMetadataProvider is passed.
        AssertThat(biomeRegistry.Count).IsGreater(0);
        // ASSUMPTION: a real background WFC run on seed 4242 yields several tile ids; a failed phase writes one.
        AssertThat(Cells(map.BackgroundLayer).Where(id => !string.IsNullOrEmpty(id)).Distinct().Count())
            .IsGreater(1);
        // ASSUMPTION: a real foreground WFC run places at least one auto-tile; a failed phase leaves it empty.
        AssertBool(Cells(map.ForegroundLayer).Any(id => !string.IsNullOrEmpty(id))).IsTrue();

        var hash = Fingerprint(map);
        GD.Print($"[WfcGridFingerprint] grid seed {GridSeed} hash {hash}");
        AssertString(hash).IsEqual(GridGolden);
    }

    private static CardSignature[] MapCards() => new[]
    {
        new CardSignature(new[] { 1f, 1f, 0f, -1f, 0f, 0.5f, 0f, 0f }),
        new CardSignature(new[] { -1f, -1f, 1f, 1f, 0f, -0.5f, 0f, 0f })
    };

    private static IEnumerable<string> Cells(string[,]? layer) =>
        layer == null ? Array.Empty<string>() : layer.Cast<string>();

    private static string Fingerprint(SimpleMapData map)
    {
        var text = new StringBuilder();
        text.Append(FormattableString.Invariant($"size {map.Size.X}x{map.Size.Y}\n"));
        AppendLayer(text, "tiles", map.TileIds);
        AppendLayer(text, "background", map.BackgroundLayer);
        AppendLayer(text, "foreground", map.ForegroundLayer);
        text.Append(FormattableString.Invariant($"start {map.PlayerStart.X},{map.PlayerStart.Y}\n"));
        AppendPositions(text, "passable", map.PassableTiles);
        AppendPositions(text, "enemies", map.EnemyPositions);

        var digest = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexString(digest).ToLowerInvariant();
    }

    private static void AppendLayer(StringBuilder text, string name, string[,]? layer)
    {
        if (layer == null)
        {
            text.Append(FormattableString.Invariant($"{name} null\n"));
            return;
        }

        text.Append(FormattableString.Invariant($"{name} {layer.GetLength(1)}x{layer.GetLength(0)}\n"));
        for (var y = 0; y < layer.GetLength(0); y++)
        {
            for (var x = 0; x < layer.GetLength(1); x++)
            {
                var tileId = layer[y, x] ?? "-";
                text.Append(FormattableString.Invariant($"{x},{y}:{tileId}\n"));
            }
        }
    }

    private static void AppendPositions(StringBuilder text, string name, IReadOnlyList<Vector2I> positions)
    {
        text.Append(FormattableString.Invariant($"{name} {positions.Count}\n"));
        for (var index = 0; index < positions.Count; index++)
        {
            text.Append(FormattableString.Invariant($"{index}:{positions[index].X},{positions[index].Y}\n"));
        }
    }
}
