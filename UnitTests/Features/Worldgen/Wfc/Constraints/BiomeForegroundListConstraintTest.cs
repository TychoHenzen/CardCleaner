using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Wfc.Constraints;

/// <summary>
/// BiomeForegroundListConstraint bans an auto-tile that is missing from the foreground list of the cell's biome, and
/// leaves every other tile alone, as it does a biome whose list names no candidate auto-tile.
/// </summary>
[TestSuite]
public class BiomeForegroundListConstraintTest
{
    private static readonly Vector2I Size = new(4, 2);
    private static readonly string[] AutoTiles = { "grass_patch", "sand_patch" };
    private static readonly string[] Tiles = { "grass_patch", "sand_patch", "plain_ground" };

    private static readonly BiomeDefinition Plains = Biome("plains", "grass_patch");
    private static readonly BiomeDefinition Desert = Biome("desert", "sand_patch");

    [TestCase]
    public static void EachCellDrawsOnlyTheAutoTilesOnItsOwnBiomesList()
    {
        var constraint = Build(position => position.X < 2 ? Plains : Desert);

        AssertThat(Modifier(constraint, new Vector2I(1, 0), "grass_patch")).IsEqual(1f);
        AssertThat(Modifier(constraint, new Vector2I(1, 0), "sand_patch")).IsEqual(0f);
        AssertThat(Modifier(constraint, new Vector2I(2, 1), "sand_patch")).IsEqual(1f);
        AssertThat(Modifier(constraint, new Vector2I(2, 1), "grass_patch")).IsEqual(0f);
    }

    [TestCase]
    public static void ATileWithNoAutoTileVariantsStaysOpenToEveryCell()
    {
        var constraint = Build(position => position.X < 2 ? Plains : Desert);

        AssertThat(Modifier(constraint, new Vector2I(0, 0), "plain_ground")).IsEqual(1f);
        AssertThat(Modifier(constraint, new Vector2I(3, 1), "plain_ground")).IsEqual(1f);
    }

    [TestCase]
    public static void ABiomeWithNoListIsNotSteered()
    {
        var constraint = Build(_ => Biome("moon"));

        foreach (var tile in Tiles)
            AssertThat(Modifier(constraint, new Vector2I(0, 1), tile)).IsEqual(1f);
    }

    [TestCase]
    public static void AListThatNamesNoCandidateAutoTileSteersNothing()
    {
        var unloaded = Biome("unloaded", "moon_dust", "plain_ground");
        var constraint = new BiomeForegroundListConstraint(
            BiomeSet.From(new[] { unloaded }), _ => unloaded, Size, new HashSet<string>(AutoTiles));

        AssertThat(Modifier(constraint, new Vector2I(0, 0), "grass_patch")).IsEqual(1f);
        AssertThat(Modifier(constraint, new Vector2I(0, 0), "sand_patch")).IsEqual(1f);
    }

    [TestCase]
    public static void ANonGridTopologyIsNotSteered()
    {
        var constraint = Build(_ => Plains);
        var star = new WfcNeighborListTopology(new[] { new[] { 1 }, new[] { 0 } }, Tiles);

        var modifier = constraint.GetProbabilityModifier(
            new WfcConstraintContext { CellId = 0, TileId = "sand_patch", Topology = star });

        AssertThat(modifier).IsEqual(1f);
    }

    private static BiomeForegroundListConstraint Build(System.Func<Vector2I, BiomeDefinition> biomeAt) =>
        new(BiomeSet.From(new[] { Plains, Desert }), biomeAt, Size, new HashSet<string>(AutoTiles));

    private static float Modifier(BiomeForegroundListConstraint constraint, Vector2I position, string tileId)
    {
        var grid = new WfcGrid(Size.X, Size.Y, Tiles);
        return constraint.GetProbabilityModifier(
            new WfcConstraintContext { CellId = grid.PositionToCellId(position), TileId = tileId, Topology = grid });
    }

    private static BiomeDefinition Biome(string id, params string[] foreground) =>
        new(id, new CardSignature(), TilePool.Empty, TilePool.Empty)
        {
            ForegroundTiles = new HashSet<string>(foreground)
        };
}
