using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using Godot;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Worldgen.Wfc;

/// <summary>
/// Pins the grid map of one seed and two cards, built from one RNG as GridTerrainPhase and the shared placement
/// build it. A grid WFC refactor must keep GridGolden: since master 17e3c3f only placement changes have moved it,
/// #710, which made the biome lists steer both layers, #712, which gave tundra and water grounds of their own, #711,
/// which gave forest and mountains grounds of their own, #713, which gave swamp and magical grounds of their own,
/// #714, which did the same for cave and volcanic, #719, which made raised rocks, hedges, bushes and mounds block
/// movement and Grass3 walkable, and #727, which gave every place of the map a signature near the cards' own instead
/// of a blank one. Its biome map is mostly plains, water and cave, with a few desert and tundra cells since #727, and
/// each of those changes still moved it. Record it again only for a change meant to move the grid map.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WfcGridFingerprintTest
{
    private const string GridGolden = "1b977959c9b9679ce8a51588d434e00e59578d9866b9096fb94b15ee08bf1e95";

    [TestCase]
    public static void DefaultSessionGridPathMatchesMasterFingerprint()
    {
        var pipeline = SeededGridPipeline.Build();

        // ASSUMPTION: the progress and cancellation profiler that GridTerrainPhase.Build installs
        // does not change the map, so the pin runs the pipeline with the default profiler.
        var map = pipeline.Generator.GeneratePopulated(SeededGridPipeline.Size, pipeline.Rng);

        // ASSUMPTION: the default biomes load in the test process, so the closest-biome lookup never
        // reaches the fallback biome, whose tile pools are empty because no ITileMetadataProvider is passed.
        AssertThat(pipeline.Biomes.Count).IsGreater(0);
        // ASSUMPTION: a real background WFC run on seed 4242 yields several tile ids; a failed phase writes one.
        AssertThat(Cells(map.BackgroundLayer).Where(id => !string.IsNullOrEmpty(id)).Distinct().Count())
            .IsGreater(1);
        // ASSUMPTION: a real foreground WFC run places at least one auto-tile; a failed phase leaves it empty.
        AssertBool(Cells(map.ForegroundLayer).Any(id => !string.IsNullOrEmpty(id))).IsTrue();

        var hash = Fingerprint(map);
        GD.Print($"[WfcGridFingerprint] grid seed {SeededGridPipeline.Seed} hash {hash}");
        AssertString(hash).IsEqual(GridGolden);
    }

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
