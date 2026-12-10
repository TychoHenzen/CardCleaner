using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;
using static CardCleaner.Tests.Features.Deckbuilder.Components.GridMapExampleMaps;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// Draws small grid maps through WorldMapTerrainRenderer into a terrain layer, as the grid map screen does, and reads
/// which ground lands where in the screen's coordinates (#679). A cell's centre is where WorldMapRuntime puts the
/// player token on it: cell * tile size + half a tile. A painted tile counts as a ground when it is the tile the
/// renderer paints all over a map of only that ground.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class GridMapGroundPlacementTest
{
    // ASSUMPTION: the example grounds are defined only in Data/Tiles/tiles.json, the catalog the game loads when the
    // Tiled map is absent, and the compiled atlas has no art for them, so the test draws them as the screen does when
    // no compiled atlas is in use. The layer gets an empty tile set of the game's tile size, because this suite checks
    // where tiles land, and loading that catalog's 5 MB tile set took a minute.
    private const string JsonCatalog = "res://Data/Tiles/tiles.json";
    private static readonly Vector2I GameTileSize = new(16, 16);
    private static TileRegistry? _registry;

    private static TileRegistry Registry
    {
        get
        {
            if (_registry != null)
                return _registry;
            _registry = new TileRegistry();
            TileCatalogLoad.LoadInto(_registry, new GodotAssetPaths(), new NoCompiledAtlas(), JsonCatalog);
            return _registry;
        }
    }

    [TestCase]
    public static void ExampleGroundsExistAndPaintDifferentTiles()
    {
        var fills = new[] { Grass, Snow, DeepWater }.Select(PaintedFill).ToList();

        AssertThat(Registry.GetTile(Grass)?.IsPassable).IsTrue();
        AssertThat(Registry.GetTile(Snow)?.IsPassable).IsTrue();
        AssertThat(Registry.GetTile(DeepWater)?.IsSolid).IsTrue();
        AssertThat(Registry.GetTile(Dirt)?.HasAutoTileVariants).IsTrue();
        AssertThat(fills.Distinct().Count()).IsEqual(3);
    }

    [TestCase]
    public static void LoneGrassCellInDeepWaterShowsAsAGrassSquareTwoCellsWideCentredOnTheCell()
    {
        var layer = Render(Size, LoneCellIn(DeepWater, Grass), Filled(string.Empty));
        try
        {
            var tile = TileSize(layer);
            var grassTiles = TilesShowing(layer, PaintedFill(Grass));
            var waterTiles = TilesShowing(layer, PaintedFill(DeepWater));

            AssertThat(grassTiles.Count).IsEqual(4);
            var square = ScreenBounds(layer, grassTiles);
            AssertThat(square.Size).IsEqual(tile * 2);
            AssertThat(square.GetCenter()).IsEqual(CellCentre(LoneCell, tile));
            AssertThat(waterTiles.Count).IsEqual(layer.GetUsedCells().Count - 4);
        }
        finally
        {
            layer.Free();
        }
    }

    [TestCase]
    public static void LoneDeepWaterCellInGrassLeavesNoDeepWaterOnScreen()
    {
        var layer = Render(Size, LoneCellIn(Grass, DeepWater), Filled(string.Empty));
        try
        {
            AssertThat(TilesShowing(layer, PaintedFill(DeepWater)).Count).IsEqual(0);
            AssertThat(TilesShowing(layer, PaintedFill(Grass)).Count).IsEqual(layer.GetUsedCells().Count);
        }
        finally
        {
            layer.Free();
        }
    }

    [TestCase]
    public static void GrassAndSnowBorderLiesWhereTheColumnsMeetWhicheverSideIsWhich()
    {
        var grassWest = Render(Size, Halves(Grass, Snow), Filled(string.Empty));
        var snowWest = Render(Size, Halves(Snow, Grass), Filled(string.Empty));
        try
        {
            var grass = PaintedFill(Grass).ToString();
            var snow = PaintedFill(Snow).ToString();
            var tile = TileSize(grassWest);
            for (var row = 0; row < Size.Y; row++)
            {
                // Column 3 spans 3 to 4 tiles from the map's left edge, column 4 spans 4 to 5.
                var y = (row + 0.5f) * tile.Y;
                var westHalfOfColumn3 = new Vector2(3.25f * tile.X, y);
                var eastHalfOfColumn4 = new Vector2(4.75f * tile.X, y);
                var border = new Vector2(4f * tile.X, y);

                AssertString(GroundAt(grassWest, westHalfOfColumn3)).IsEqual(grass);
                AssertString(GroundAt(grassWest, eastHalfOfColumn4)).IsEqual(snow);
                AssertString(GroundAt(snowWest, westHalfOfColumn3)).IsEqual(snow);
                AssertString(GroundAt(snowWest, eastHalfOfColumn4)).IsEqual(grass);
                AssertString(GroundAt(snowWest, border)).IsEqual(GroundAt(grassWest, border));
            }
        }
        finally
        {
            grassWest.Free();
            snowWest.Free();
        }
    }

    [TestCase]
    public static void LoneDirtCellPatchIsCentredOnItsOwnSquare()
    {
        var layer = Render(Size, Filled(Grass), LoneCellIn(string.Empty, Dirt));
        try
        {
            var grass = PaintedFill(Grass);
            var dirtPieces = layer.GetUsedCells().Where(cell => PaintedTile.Of(layer, cell) != grass).ToList();

            AssertThat(dirtPieces.Count).IsEqual(4);
            AssertThat(ScreenBounds(layer, dirtPieces).GetCenter()).IsEqual(CellCentre(LoneCell, TileSize(layer)));
        }
        finally
        {
            layer.Free();
        }
    }

    [TestCase]
    public static void CameraCentresOnTheDrawnGround()
    {
        var layer = Render(Size, Filled(Grass), Filled(string.Empty));
        var viewport = new SubViewport();
        var camera = new Camera2D { Name = "Camera2D" };
        viewport.AddChild(camera);
        try
        {
            var tile = TileSize(layer);
            var rig = new WorldMapCameraRig(viewport);
            rig.ResizeViewport(Size, (int)tile.X);
            rig.FitToMap(layer, (int)tile.X);

            // The ground reaches half a tile past the outer cells on every side, so its centre is the grid's centre.
            AssertThat(camera.Position).IsEqual(new Vector2(Size.X * tile.X / 2f, Size.Y * tile.Y / 2f));
        }
        finally
        {
            viewport.Free();
            layer.Free();
        }
    }

    private static TileMapLayer Render(Vector2I size, string[,] background, string[,] foreground)
    {
        var layer = new TileMapLayer { TileSet = new TileSet { TileSize = GameTileSize } };
        var renderer = new WorldMapTerrainRenderer(
            layer, null, null, null, Registry, TerrainTransitions.Create(null, null));
        renderer.RenderTerrainTransitions(new SimpleMapData
        {
            TileIds = background,
            BackgroundLayer = background,
            ForegroundLayer = foreground,
            Size = size
        });
        return layer;
    }

    private static PaintedTile PaintedFill(string ground)
    {
        var size = new Vector2I(2, 2);
        var layer = Render(size, Filled(size, ground), Filled(size, string.Empty));
        try
        {
            return PaintedTile.Of(layer, Vector2I.Zero);
        }
        finally
        {
            layer.Free();
        }
    }

    private static List<Vector2I> TilesShowing(TileMapLayer layer, PaintedTile painted) =>
        layer.GetUsedCells().Where(cell => PaintedTile.Of(layer, cell) == painted).ToList();

    // The tile under a point of the screen, as text so a failed comparison names both tiles.
    private static string GroundAt(TileMapLayer layer, Vector2 screenPoint) =>
        PaintedTile.Of(layer, layer.LocalToMap(screenPoint - layer.Position)).ToString();

    private static Rect2 ScreenBounds(TileMapLayer layer, IEnumerable<Vector2I> cells)
    {
        var tile = TileSize(layer);
        var rects = cells.Select(cell => new Rect2(layer.Position + layer.MapToLocal(cell) - (tile / 2), tile));
        return rects.Aggregate((bounds, rect) => bounds.Merge(rect));
    }

    private static Vector2 TileSize(TileMapLayer layer) => layer.TileSet.TileSize;

    private static Vector2 CellCentre(Vector2I cell, Vector2 tile) => ((Vector2)cell * tile) + (tile / 2);

    /// <summary>The tile a layer paints into a cell.</summary>
    private readonly record struct PaintedTile(int Source, Vector2I Atlas, int Alternative)
    {
        public static PaintedTile Of(TileMapLayer layer, Vector2I cell) =>
            new(layer.GetCellSourceId(cell), layer.GetCellAtlasCoords(cell), layer.GetCellAlternativeTile(cell));
    }

    private sealed class NoCompiledAtlas : ICompiledAtlasSource
    {
        public bool IsAvailable(string? mappingPath) => false;

        public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath) => null;

        public bool CanBuild(string? mappingPath) => false;
    }
}
