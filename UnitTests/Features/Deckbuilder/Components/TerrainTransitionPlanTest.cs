using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Tests.Mocks;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// What the terrain layer shows for a map: one overlay cell for each visual tile of the dual grid, the atlas tile
/// the resolver gives it, nothing when the map has no terrain data, and a warning for a tile the registry lacks.
/// </summary>
[TestSuite]
public class TerrainTransitionPlanTest
{
    private const string Grass = "grass";

    [TestCase]
    public static void AMapWithoutTerrainDataDrawsNothingAndSaysSo()
    {
        var map = Substitute.For<IGridMap>();
        map.BackgroundLayer.Returns((string[,]?)null);

        var drawing = TerrainTransitionPlan.Plan(map, Registry(), new FixedResolver());

        AssertThat(drawing.HasTerrain).IsFalse();
        AssertThat(drawing.Cells.Count).IsEqual(0);
        AssertThat(drawing.Report.ToArray()).ContainsExactly(
            "[DUAL-GRID] No terrain data available, skipping dual-grid rendering");
    }

    [TestCase]
    public static void AMapOfGrassDrawsAVisualTileForEveryCornerOfTheDualGrid()
    {
        var drawing = TerrainTransitionPlan.Plan(GrassMap(2, 2), Registry(), new FixedResolver());

        AssertThat(drawing.HasTerrain).IsTrue();
        AssertThat(drawing.Cells.Count).IsEqual(9);
        AssertThat(drawing.Cells.Select(cell => cell.Cell).Distinct().Count()).IsEqual(9);
        AssertThat(drawing.Cells.All(cell => cell.SourceId == 7 && cell.AtlasCoords == new Vector2I(3, 5))).IsTrue();
        AssertThat(drawing.Report.ToArray()).ContainsExactly(
            "[DUAL-GRID] Rendered 9 terrain tiles (9 transitions) using compiled atlas");
    }

    [TestCase]
    public static void AResolverWithoutTheCompiledAtlasIsNamedInTheReport()
    {
        var drawing = TerrainTransitionPlan.Plan(GrassMap(1, 1), Registry(), new FixedResolver(false));

        AssertThat(drawing.Report[0]).EndsWith("using FALLBACK (no compiled atlas)");
    }

    [TestCase]
    public static void ATileTheRegistryLacksIsNotDrawnAndIsNamedInAWarning()
    {
        var drawing = TerrainTransitionPlan.Plan(GrassMap(1, 1), new MockTileRegistry(), new FixedResolver());

        AssertThat(drawing.Cells.Count).IsEqual(0);
        AssertThat(drawing.Report.Any(line => line.Contains("Missing tiles: "))).IsTrue();
    }

    [TestCase]
    public static void TheLayerSitsHalfATileUpAndLeftOfTheGridAndNowhereWithoutATileSet()
    {
        AssertThat(TerrainTransitionPlan.LayerOffset(new Vector2I(16, 16))).IsEqual(new Vector2(-8, -8));
        AssertThat(TerrainTransitionPlan.LayerOffset(new Vector2I(32, 16))).IsEqual(new Vector2(-16, -8));
        AssertThat(TerrainTransitionPlan.LayerOffset(null)).IsEqual(Vector2.Zero);
    }

    private static IGridMap GrassMap(int width, int height)
    {
        var map = Substitute.For<IGridMap>();
        map.Size.Returns(new Vector2I(width, height));
        var background = new string[height, width];
        var foreground = new string[height, width];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            background[y, x] = Grass;
            foreground[y, x] = string.Empty;
        }

        map.BackgroundLayer.Returns(background);
        map.ForegroundLayer.Returns(foreground);
        return map;
    }

    private static MockTileRegistry Registry()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition(Grass, "Grass", TilePassability.Passable, Vector2I.Zero));
        return registry;
    }

    private sealed class FixedResolver(bool usingCompiledAtlas = true) : ITerrainTransitionResolver
    {
        public bool UsingCompiledAtlas => usingCompiledAtlas;

        public TileRenderCoordinates Resolve(
            TileDefinition baseTile,
            TileDefinition? topTile,
            string baseTileId,
            string topTileId,
            int bitmask,
            ref int transitionsResolved)
        {
            transitionsResolved++;
            return new TileRenderCoordinates(7, new Vector2I(3, 5));
        }
    }
}
