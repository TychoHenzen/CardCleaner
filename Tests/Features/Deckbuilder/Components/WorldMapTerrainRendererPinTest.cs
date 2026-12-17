using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// Pins the cells that WorldMapTerrainRenderer draws into its four layers for one seeded grid map.
/// The map is the one SeededGridPipeline makes, which WfcGridFingerprintTest pins too. A change to the rendering
/// path must keep these cells, their source ids, atlas coordinates and alternative tiles exactly. #679
/// re-recorded the golden: a visual tile's base ground no longer comes from its north-west cell but from the
/// walkable ground on most of its four cells.
/// #710 re-recorded it again, when the biome lists began to steer the grid map's two layers, #712 once more, when
/// tundra and water got grounds of their own and the compiled atlas was built again with them, #711 once more,
/// when forest and mountains began to draw grounds of their own, #713 once more, when swamp and magical got grounds
/// of their own, and #714 again, when cave and volcanic got theirs. That makes #710 to #714, every biome. #719
/// re-recorded it, when raised rocks, hedges, bushes and mounds began to block movement and Grass3 became walkable,
/// and #727 once more, when the card gradient stopped giving a blank signature to most places, so the cards decide
/// which biomes the map holds.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WorldMapTerrainRendererPinTest
{
    private const string Golden = "39c22e297d5b2704b22883d9feb5aab933112bebab4b9aa78c1dbb16c638fa69";

    [TestCase]
    public static void SeededMapRendersTheSameCellsIntoAllFourLayers()
    {
        var pipeline = SeededGridPipeline.Build();
        var map = pipeline.Generator.GenerateTerrain(SeededGridPipeline.Size);

        var terrain = new TileMapLayer();
        var decoration = new TileMapLayer();
        var structure = new TileMapLayer();
        var effect = new TileMapLayer();
        try
        {
            var tileSet = CompiledAtlasLoader.LoadCompiledTileSet();
            terrain.TileSet = tileSet;
            decoration.TileSet = tileSet;
            structure.TileSet = tileSet;
            effect.TileSet = tileSet;

            var renderer = new WorldMapTerrainRenderer(
                terrain, decoration, structure, effect, pipeline.Tiles,
                TerrainTransitions.Create(
                    GameTransitionResolver.Shared,
                    CompiledAtlasLoader.LoadMapping()));
            renderer.RenderTerrainTransitions(map);
            renderer.RenderNonTerrainTiles(map);

            var layers = new[] { terrain, decoration, structure, effect };
            // ASSUMPTION: the seeded map draws at least one terrain cell, so an empty terrain layer means the
            // render path did nothing rather than matched the golden.
            AssertThat(terrain.GetUsedCells().Count).IsGreater(0);
            // The compiled atlas creates a transition tile only when a cell first shows it, so every painted
            // terrain cell must have its tile.
            var cellsWithoutTile = terrain.GetUsedCells().Where(cell => terrain.GetCellTileData(cell) == null);
            AssertThat(string.Join(", ", cellsWithoutTile)).IsEmpty();

            var hash = Fingerprint(layers);
            GD.Print("[WorldMapTerrainRendererPin] hash " + hash);
            AssertString(hash).IsEqual(Golden);
        }
        finally
        {
            terrain.Free();
            decoration.Free();
            structure.Free();
            effect.Free();
        }
    }

    private static string Fingerprint(TileMapLayer[] layers)
    {
        var text = new StringBuilder();
        for (var index = 0; index < layers.Length; index++)
        {
            var layer = layers[index];
            var cells = layer.GetUsedCells()
                .OrderBy(cell => cell.Y)
                .ThenBy(cell => cell.X)
                .ToList();
            foreach (var cell in cells)
            {
                var source = layer.GetCellSourceId(cell);
                var atlas = layer.GetCellAtlasCoords(cell);
                var alternative = layer.GetCellAlternativeTile(cell);
                text.Append(FormattableString.Invariant($"{index}:{cell.X},{cell.Y}:{source}:{atlas}:{alternative}\n"));
            }
        }

        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()));
        return Convert.ToHexString(digest).ToLowerInvariant();
    }
}
