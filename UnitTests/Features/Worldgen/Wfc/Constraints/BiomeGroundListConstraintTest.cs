using System.Collections.Generic;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Worldgen.Wfc.Constraints;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Wfc.Constraints;

/// <summary>
/// BiomeGroundListConstraint gives a tile on the passable list of the cell's biome that list's weight, bans any other
/// tile in that cell, and leaves a biome whose list names no candidate tile alone.
/// </summary>
[TestSuite]
public class BiomeGroundListConstraintTest
{
    private static readonly Vector2I Size = new(4, 2);
    private static readonly string[] Tiles = { "grass_a", "grass_b", "sand_a", "sand_b" };

    private static readonly BiomeDefinition Plains = Biome("plains", ("grass_a", 0.75f), ("grass_b", 0.25f));
    private static readonly BiomeDefinition Desert = Biome("desert", ("sand_a", 1f), ("sand_b", 0.5f));
    private static readonly BiomeDefinition Unlisted = Biome("moon", ("moon_dust", 1f));

    [TestCase]
    public static void ATileOnTheListGetsItsListWeight()
    {
        var constraint = Build(_ => Plains);

        AssertThat(Modifier(constraint, new Vector2I(1, 1), "grass_a")).IsEqual(0.75f);
        AssertThat(Modifier(constraint, new Vector2I(1, 1), "grass_b")).IsEqual(0.25f);
    }

    [TestCase]
    public static void ATileOffTheListIsBannedInThatCell()
    {
        var constraint = Build(_ => Plains);

        AssertThat(Modifier(constraint, new Vector2I(0, 0), "sand_a")).IsEqual(0f);
        AssertThat(Modifier(constraint, new Vector2I(3, 1), "sand_b")).IsEqual(0f);
    }

    [TestCase]
    public static void EachCellReadsTheListOfItsOwnBiome()
    {
        var constraint = Build(position => position.X < 2 ? Plains : Desert);

        AssertThat(Modifier(constraint, new Vector2I(1, 0), "grass_a")).IsEqual(0.75f);
        AssertThat(Modifier(constraint, new Vector2I(1, 0), "sand_a")).IsEqual(0f);
        AssertThat(Modifier(constraint, new Vector2I(2, 0), "sand_a")).IsEqual(1f);
        AssertThat(Modifier(constraint, new Vector2I(2, 0), "grass_a")).IsEqual(0f);
    }

    [TestCase]
    public static void ABiomeWhoseListNamesNoCandidateTileIsNotSteered()
    {
        var constraint = Build(_ => Unlisted);

        foreach (var tile in Tiles)
            AssertThat(Modifier(constraint, new Vector2I(2, 1), tile)).IsEqual(1f);
    }

    [TestCase]
    public static void ABiomeOutsideTheSetIsNotSteered()
    {
        var constraint = Build(_ => Biome("elsewhere", ("grass_a", 1f)));

        AssertThat(Modifier(constraint, new Vector2I(0, 1), "sand_a")).IsEqual(1f);
    }

    [TestCase]
    public static void ANameOutsideTheCandidateTilesSteersNothing()
    {
        var biomes = BiomeSet.From(new[] { Plains });
        var constraint = new BiomeGroundListConstraint(
            biomes, _ => Plains, Size, new HashSet<string> { "sand_a", "sand_b" });

        // The list names only grass tiles, and none of them can be drawn, so the biome keeps every candidate.
        AssertThat(Modifier(constraint, new Vector2I(0, 0), "sand_a")).IsEqual(1f);
        AssertThat(Modifier(constraint, new Vector2I(0, 0), "sand_b")).IsEqual(1f);
    }

    [TestCase]
    public static void AZeroWeightEntryDoesNotCountAsNamingATile()
    {
        var banned = Biome("banned", ("grass_a", 0f));
        var constraint = new BiomeGroundListConstraint(
            BiomeSet.From(new[] { banned }), _ => banned, Size, new HashSet<string>(Tiles));

        AssertThat(Modifier(constraint, new Vector2I(0, 0), "grass_a")).IsEqual(1f);
    }

    [TestCase]
    public static void ANonGridTopologyIsNotSteered()
    {
        var constraint = Build(_ => Plains);
        var star = new WfcNeighborListTopology(new[] { new[] { 1 }, new[] { 0 } }, Tiles);

        var modifier = constraint.GetProbabilityModifier(
            new WfcConstraintContext { CellId = 0, TileId = "sand_a", Topology = star });

        AssertThat(modifier).IsEqual(1f);
    }

    [TestCase]
    public static void TheBiomeOfACellIsReadOnceWhenTheConstraintIsBuilt()
    {
        var reads = 0;
        var constraint = Build(_ =>
        {
            reads++;
            return Plains;
        });

        Modifier(constraint, new Vector2I(0, 0), "grass_a");
        Modifier(constraint, new Vector2I(0, 0), "sand_a");

        AssertThat(reads).IsEqual(Size.X * Size.Y);
    }

    private static BiomeGroundListConstraint Build(System.Func<Vector2I, BiomeDefinition> biomeAt) =>
        new(BiomeSet.From(new[] { Plains, Desert }), biomeAt, Size, new HashSet<string>(Tiles));

    private static float Modifier(BiomeGroundListConstraint constraint, Vector2I position, string tileId)
    {
        var grid = new WfcGrid(Size.X, Size.Y, Tiles);
        return constraint.GetProbabilityModifier(
            new WfcConstraintContext { CellId = grid.PositionToCellId(position), TileId = tileId, Topology = grid });
    }

    private static BiomeDefinition Biome(string id, params (string Tile, float Weight)[] list)
    {
        var pool = new TilePool.Builder();
        foreach (var (tile, weight) in list)
            pool.Add(tile, weight);

        return new BiomeDefinition(id, new CardSignature(), pool.Build(), TilePool.Empty);
    }
}
