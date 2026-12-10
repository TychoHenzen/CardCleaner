using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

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
    // ASSUMPTION: these grounds are defined only in Data/Tiles/tiles.json, the catalog the game loads when the Tiled
    // map is absent, and the compiled atlas has no art for them, so the test draws them as the screen does when no
    // compiled atlas is in use. The layer gets an empty tile set of the game's tile size, because this suite checks
    // where tiles land, and loading that catalog's 5 MB tile set took a minute.
    private const string JsonCatalog = "res://Data/Tiles/tiles.json";
    private const string Grass = "grass";
    private const string Snow = "tundra_snow";
    private const string DeepWater = "water_deep";
    private const string Dirt = "dirt";
    private static readonly Vector2I MapSize = new(9, 7);
    private static readonly Vector2I LoneCell = new(4, 3);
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
        var background = Filled(MapSize, DeepWater);
        background[LoneCell.Y, LoneCell.X] = Grass;
        var layer = Render(MapSize, background, Filled(MapSize, string.Empty));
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
        var background = Filled(MapSize, Grass);
        background[LoneCell.Y, LoneCell.X] = DeepWater;
        var layer = Render(MapSize, background, Filled(MapSize, string.Empty));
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
        var grassWest = Render(MapSize, Halves(Grass, Snow), Filled(MapSize, string.Empty));
        var snowWest = Render(MapSize, Halves(Snow, Grass), Filled(MapSize, string.Empty));
        try
        {
            var grass = PaintedFill(Grass);
            var snow = PaintedFill(Snow);
            var tile = TileSize(grassWest);
            for (var row = 0; row < MapSize.Y; row++)
            {
                // Column 3 spans 3 to 4 tiles from the map's left edge, column 4 spans 4 to 5.
                var y = (row + 0.5f) * tile.Y;
                var westHalfOfColumn3 = new Vector2(3.25f * tile.X, y);
                var eastHalfOfColumn4 = new Vector2(4.75f * tile.X, y);
                var border = new Vector2(4f * tile.X, y);

                AssertThat(GroundAt(grassWest, westHalfOfColumn3)).IsEqual(grass);
                AssertThat(GroundAt(grassWest, eastHalfOfColumn4)).IsEqual(snow);
                AssertThat(GroundAt(snowWest, westHalfOfColumn3)).IsEqual(snow);
                AssertThat(GroundAt(snowWest, eastHalfOfColumn4)).IsEqual(grass);
                AssertThat(GroundAt(snowWest, border)).IsEqual(GroundAt(grassWest, border));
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
        var foreground = Filled(MapSize, string.Empty);
        foreground[LoneCell.Y, LoneCell.X] = Dirt;
        var layer = Render(MapSize, Filled(MapSize, Grass), foreground);
        try
        {
            var grass = PaintedFill(Grass);
            var dirtPieces = layer.GetUsedCells().Where(cell => Painted(layer, cell) != grass).ToList();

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
        var layer = Render(MapSize, Filled(MapSize, Grass), Filled(MapSize, string.Empty));
        var viewport = new SubViewport();
        var camera = new Camera2D { Name = "Camera2D" };
        viewport.AddChild(camera);
        try
        {
            var tile = TileSize(layer);
            var rig = new WorldMapCameraRig(viewport);
            rig.ResizeViewport(MapSize, (int)tile.X);
            rig.FitToMap(layer, (int)tile.X);

            // The ground reaches half a tile past the outer cells on every side, so its centre is the grid's centre.
            AssertThat(camera.Position).IsEqual(new Vector2(MapSize.X * tile.X / 2f, MapSize.Y * tile.Y / 2f));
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

    private static (int Source, Vector2I Atlas, int Alternative) PaintedFill(string ground)
    {
        var size = new Vector2I(2, 2);
        var layer = Render(size, Filled(size, ground), Filled(size, string.Empty));
        try
        {
            return Painted(layer, Vector2I.Zero);
        }
        finally
        {
            layer.Free();
        }
    }

    private static (int Source, Vector2I Atlas, int Alternative) Painted(TileMapLayer layer, Vector2I cell) =>
        (layer.GetCellSourceId(cell), layer.GetCellAtlasCoords(cell), layer.GetCellAlternativeTile(cell));

    private static List<Vector2I> TilesShowing(TileMapLayer layer, (int, Vector2I, int) painted) =>
        layer.GetUsedCells().Where(cell => Painted(layer, cell) == painted).ToList();

    private static (int Source, Vector2I Atlas, int Alternative) GroundAt(TileMapLayer layer, Vector2 screenPoint) =>
        Painted(layer, layer.LocalToMap(screenPoint - layer.Position));

    private static Rect2 ScreenBounds(TileMapLayer layer, IEnumerable<Vector2I> cells)
    {
        var tile = TileSize(layer);
        var rects = cells.Select(cell => new Rect2(layer.Position + layer.MapToLocal(cell) - (tile / 2), tile));
        return rects.Aggregate((bounds, rect) => bounds.Merge(rect));
    }

    private static Vector2 TileSize(TileMapLayer layer) => layer.TileSet.TileSize;

    private static Vector2 CellCentre(Vector2I cell, Vector2 tile) => ((Vector2)cell * tile) + (tile / 2);

    private static string[,] Filled(Vector2I size, string ground)
    {
        var grid = new string[size.Y, size.X];
        for (var y = 0; y < size.Y; y++)
        for (var x = 0; x < size.X; x++)
            grid[y, x] = ground;
        return grid;
    }

    // Columns 0 to 3 hold the western ground and columns 4 to 8 the eastern one.
    private static string[,] Halves(string west, string east)
    {
        var grid = Filled(MapSize, east);
        for (var y = 0; y < MapSize.Y; y++)
        for (var x = 0; x < 4; x++)
            grid[y, x] = west;
        return grid;
    }

    private sealed class NoCompiledAtlas : ICompiledAtlasSource
    {
        public bool IsAvailable(string? mappingPath) => false;

        public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath) => null;

        public bool CanBuild(string? mappingPath) => false;
    }
}
