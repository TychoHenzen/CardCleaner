using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Tests.Mocks;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// Pins the ground DualGridOverlayBuilder puts under each visual tile of the grid world map (#679). Walkable ground
/// beats blocked ground, the ground on more of a tile's four cells beats the other, and a fixed order settles a tie,
/// so the pick never depends on which corner comes first. Visual tiles (x, y) to (x + 1, y + 1) are the four that
/// touch data cell (x, y); GridMapGroundPlacementTest checks where the renderer draws them.
/// </summary>
[TestSuite]
public class DualGridOverlayBuilderBaseGroundTest
{
    private const string Grass = "grass";
    private const string Snow = "tundra_snow";
    private const string DeepWater = "water_deep";
    private const string Dirt = "dirt";
    private static readonly Vector2I MapSize = new(9, 7);
    private static readonly Vector2I LoneCell = new(4, 3);

    [TestCase]
    public static void LoneWalkableCellCoversTheFourTilesThatTouchIt()
    {
        var background = Filled(DeepWater);
        background[LoneCell.Y, LoneCell.X] = Grass;

        var overlays = Build(background, Filled(string.Empty));

        AssertThat(Positions(overlays, Grass)).IsEqual(Positions(TouchingTiles(LoneCell)));
        AssertThat(overlays.Count(overlay => overlay.Value.BaseTileId == DeepWater)).IsEqual(overlays.Count - 4);
    }

    [TestCase]
    public static void LoneBlockedCellInWalkableGroundShowsNowhere()
    {
        var background = Filled(Grass);
        background[LoneCell.Y, LoneCell.X] = DeepWater;

        var overlays = Build(background, Filled(string.Empty));

        AssertThat(Positions(overlays, DeepWater)).IsEmpty();
        AssertThat(overlays.Count(overlay => overlay.Value.BaseTileId == Grass)).IsEqual(overlays.Count);
    }

    [TestCase]
    public static void BorderBetweenTwoWalkableGroundsDoesNotDependOnWhichSideIsWhich()
    {
        var grassWest = Build(Halves(Grass, Snow), Filled(string.Empty));
        var snowWest = Build(Halves(Snow, Grass), Filled(string.Empty));

        for (var y = 0; y <= MapSize.Y; y++)
        {
            // Visual column 3 touches data columns 2 and 3, column 5 touches 4 and 5, and column 4 sits on the border.
            AssertThat(grassWest[new Vector2I(3, y)].BaseTileId).IsEqual(Grass);
            AssertThat(grassWest[new Vector2I(5, y)].BaseTileId).IsEqual(Snow);
            AssertThat(snowWest[new Vector2I(3, y)].BaseTileId).IsEqual(Snow);
            AssertThat(snowWest[new Vector2I(5, y)].BaseTileId).IsEqual(Grass);
            AssertThat(snowWest[new Vector2I(4, y)].BaseTileId).IsEqual(grassWest[new Vector2I(4, y)].BaseTileId);
        }
    }

    [TestCase]
    public static void PickIsTheSameWhicheverCornerHoldsWhichGround()
    {
        string[][] arrangements =
        {
            new[] { Grass, Snow, Snow, Grass },
            new[] { Snow, Grass, Grass, Snow },
            new[] { Grass, Grass, Snow, Snow },
            new[] { Snow, Snow, Grass, Grass }
        };

        var picks = arrangements.Select(corners => BuildTwoByTwo(corners)[Vector2I.One].BaseTileId).Distinct();

        AssertThat(string.Join(" ", picks)).IsEqual(Grass);
    }

    [TestCase]
    public static void GroundOnMoreCornersCoversTheTile()
    {
        var snowMajority = BuildTwoByTwo(new[] { Grass, Snow, Snow, Snow });
        var grassMajority = BuildTwoByTwo(new[] { Snow, Grass, Grass, Grass });

        AssertThat(snowMajority[Vector2I.One].BaseTileId).IsEqual(Snow);
        AssertThat(grassMajority[Vector2I.One].BaseTileId).IsEqual(Grass);
    }

    [TestCase]
    public static void CellsWithNoGroundShowTheDefaultWalkableGround()
    {
        var overlays = Build(Filled(string.Empty), Filled(string.Empty));

        AssertThat(overlays.Count).IsEqual((MapSize.X + 1) * (MapSize.Y + 1));
        AssertThat(overlays.Count(overlay => overlay.Value.BaseTileId == Grass)).IsEqual(overlays.Count);
    }

    [TestCase]
    public static void LoneBlendedCellKeepsItsFourAgreeingEdgePieces()
    {
        var foreground = Filled(string.Empty);
        foreground[LoneCell.Y, LoneCell.X] = Dirt;

        var overlays = Build(Filled(Grass), foreground);

        // Each of the four pieces shows dirt in the corner that touches the dirt cell, so together they make one patch.
        var touching = TouchingTiles(LoneCell);
        var bitmasks = touching.Select(position => overlays[position].Bitmask).ToArray();
        AssertThat(bitmasks).ContainsExactly(
            (int)NeighborCorner.SouthEast,
            (int)NeighborCorner.SouthWest,
            (int)NeighborCorner.NorthEast,
            (int)NeighborCorner.NorthWest);
        AssertThat(Positions(overlays.Where(overlay => overlay.Value.TopTileId == Dirt))).IsEqual(Positions(touching));
        AssertThat(touching.All(position => overlays[position].BaseTileId == Grass)).IsTrue();
        var violations = BitmaskConsistencyValidator.ValidateConsistency(overlays, MapSize.X + 1, MapSize.Y + 1);
        AssertThat(violations.Count).IsEqual(0);
    }

    private static Dictionary<Vector2I, (string BaseTileId, string TopTileId, int Bitmask)> Build(
        string[,] background,
        string[,] foreground)
    {
        return new DualGridOverlayBuilder(Registry(), Grass).Build(background, foreground, MapSize);
    }

    // The corners of a 2 by 2 map in the order north-west, north-east, south-west, south-east; visual tile (1, 1)
    // touches all four cells.
    private static Dictionary<Vector2I, (string BaseTileId, string TopTileId, int Bitmask)> BuildTwoByTwo(
        string[] corners)
    {
        var background = new[,] { { corners[0], corners[1] }, { corners[2], corners[3] } };
        var foreground = new[,] { { string.Empty, string.Empty }, { string.Empty, string.Empty } };
        return new DualGridOverlayBuilder(Registry(), Grass).Build(background, foreground, new Vector2I(2, 2));
    }

    private static MockTileRegistry Registry()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition(Grass, "Grass", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition(Snow, "Snow", TilePassability.Passable, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition(DeepWater, "Deep Water", TilePassability.Solid, Vector2I.Zero));
        registry.RegisterTile(new TileDefinition(
            Dirt,
            "Dirt",
            TilePassability.Passable,
            Vector2I.Zero,
            new TileDefinitionOptions { AutoTileVariants = new Vector2I?[16] }));
        return registry;
    }

    // In the order north-west, north-east, south-west, south-east of the cell.
    private static Vector2I[] TouchingTiles(Vector2I cell) =>
        new[] { cell, cell + Vector2I.Right, cell + Vector2I.Down, cell + Vector2I.One };

    private static string Positions(
        IEnumerable<KeyValuePair<Vector2I, (string BaseTileId, string TopTileId, int Bitmask)>> overlays) =>
        Positions(overlays.Select(overlay => overlay.Key));

    private static string Positions(
        Dictionary<Vector2I, (string BaseTileId, string TopTileId, int Bitmask)> overlays,
        string baseTileId) =>
        Positions(overlays.Where(overlay => overlay.Value.BaseTileId == baseTileId));

    private static string Positions(IEnumerable<Vector2I> positions) =>
        string.Join(" ", positions.OrderBy(position => position.Y).ThenBy(position => position.X));

    private static string[,] Filled(string ground)
    {
        var grid = new string[MapSize.Y, MapSize.X];
        for (var y = 0; y < MapSize.Y; y++)
        for (var x = 0; x < MapSize.X; x++)
            grid[y, x] = ground;
        return grid;
    }

    // Columns 0 to 3 hold the western ground and columns 4 to 8 the eastern one.
    private static string[,] Halves(string west, string east)
    {
        var grid = Filled(east);
        for (var y = 0; y < MapSize.Y; y++)
        for (var x = 0; x < 4; x++)
            grid[y, x] = west;
        return grid;
    }
}
