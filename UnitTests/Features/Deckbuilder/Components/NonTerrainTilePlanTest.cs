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
/// What the decoration, structure and effect layers show: each non-terrain tile on its own layer, a tile that spans
/// several cells covering them all and cut off at the map's edge, and no tile for a layer the screen lacks.
/// </summary>
[TestSuite]
public class NonTerrainTilePlanTest
{
    [TestCase]
    public static void ATerrainTileDrawsNothingOnTheseLayers()
    {
        var drawing = Plan(MapOf(new[,] { { "grass" } }), _ => true);

        AssertThat(drawing.Cells.Count).IsEqual(0);
        AssertThat(drawing.Report).IsNull();
    }

    [TestCase]
    public static void AMultiCellStructureCoversItsCellsWithConsecutiveAtlasTiles()
    {
        var drawing = Plan(MapOf(new[,] { { "tree", "grass" }, { "grass", "grass" } }), _ => true);

        AssertThat(drawing.Cells.Select(cell => (cell.Cell, cell.AtlasCoords)).ToArray()).ContainsExactly(
            (new Vector2I(0, 0), new Vector2I(5, 6)), (new Vector2I(1, 0), new Vector2I(6, 6)),
            (new Vector2I(0, 1), new Vector2I(5, 7)), (new Vector2I(1, 1), new Vector2I(6, 7)));
        AssertThat(drawing.Cells.All(cell => cell.Layer == TileLayer.Structure && cell.SourceId == 9)).IsTrue();
        AssertThat(drawing.Report).IsEqual("[NON-TERRAIN] Rendered 1 structures, 0 decorations, 0 effects");
    }

    [TestCase]
    public static void ACellOutsideTheMapIsLeftOut()
    {
        var drawing = Plan(MapOf(new[,] { { "grass", "tree" } }), _ => true);

        AssertThat(drawing.Cells.Select(cell => cell.Cell).ToArray()).ContainsExactly(new Vector2I(1, 0));
    }

    [TestCase]
    public static void ATileOfALayerTheScreenLacksIsNotDrawnOrCounted()
    {
        var drawing = Plan(MapOf(new[,] { { "tree" } }), layer => layer != TileLayer.Structure);

        AssertThat(drawing.Cells.Count).IsEqual(0);
        AssertThat(drawing.Report).IsNull();
    }

    private static NonTerrainDrawing Plan(IGridMap map, System.Func<TileLayer, bool> hasLayer)
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition("grass", "Grass", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition(
            "tree", "Tree", TilePassability.Solid, new Vector2I(5, 6),
            new TileDefinitionOptions { SourceId = 9, Layer = TileLayer.Structure, Size = new Vector2I(2, 2) }));
        return NonTerrainTilePlan.Plan(map, new TileRenderInfoResolver(registry), hasLayer);
    }

    private static IGridMap MapOf(string[,] tiles)
    {
        var map = Substitute.For<IGridMap>();
        map.Size.Returns(new Vector2I(tiles.GetLength(1), tiles.GetLength(0)));
        map.GetTileId(Arg.Any<Vector2I>()).Returns(call =>
        {
            var cell = call.Arg<Vector2I>();
            return tiles[cell.Y, cell.X];
        });
        return map;
    }
}
