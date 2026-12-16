using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// Pins the cells that WorldMapTerrainRenderer draws into its four layers for one seeded grid map.
/// The map is built as WfcGridFingerprintTest builds it. A change to the rendering path must keep these cells,
/// their source ids, atlas coordinates and alternative tiles exactly. #679 re-recorded the golden: a visual tile's base
/// ground no longer comes from its north-west cell but from the walkable ground on most of its four cells.
/// #710 re-recorded it again, when the biome lists began to steer the grid map's two layers, #712 once more, when
/// tundra and water got grounds of their own and the compiled atlas was built again with them, and #711 once more,
/// when forest and mountains began to draw grounds of their own.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WorldMapTerrainRendererPinTest
{
    private const string Golden = "34a42f1c0adfd0b8e991ff1e2158ed2efd1d40d5cc76f93cc7e9663183bb605f";
    private const ulong GridSeed = 4242;
    private static readonly Vector2I GridSize = new(16, 12);

    [TestCase]
    public static void SeededMapRendersTheSameCellsIntoAllFourLayers()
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
        var map = generator.GenerateTerrain(GridSize);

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
                terrain, decoration, structure, effect, tileRegistry,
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

    private static CardSignature[] MapCards() => new[]
    {
        new CardSignature(new[] { 1f, 1f, 0f, -1f, 0f, 0.5f, 0f, 0f }),
        new CardSignature(new[] { -1f, -1f, 1f, 1f, 0f, -0.5f, 0f, 0f })
    };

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
