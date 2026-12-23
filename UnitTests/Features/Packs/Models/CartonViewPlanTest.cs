using System;
using System.Linq;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Tests.Features.Packs.Models;

[TestSuite]
public class CartonViewPlanTest
{
    private const string PackScene = "res://Scenes/Shop/Items/Pack.tscn";
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";

    private static BoxContents Packed(params StoredItem[] items) =>
        BoxContents.Packed(CartonSpace.Packer(), items).Contents;

    // Within the box's inside, give or take 2 mm, for a block of size turned by the pose's basis about its centre.
    private static bool InsideTheWalls(Transform3D pose, Vector3 size)
    {
        const float tolerance = 0.002f;
        var turn = pose.Basis;
        var reach = new Vector3(
            MathF.Abs(turn.X.X) * size.X + MathF.Abs(turn.Y.X) * size.Y + MathF.Abs(turn.Z.X) * size.Z,
            MathF.Abs(turn.X.Y) * size.X + MathF.Abs(turn.Y.Y) * size.Y + MathF.Abs(turn.Z.Y) * size.Z,
            MathF.Abs(turn.X.Z) * size.X + MathF.Abs(turn.Y.Z) * size.Y + MathF.Abs(turn.Z.Z) * size.Z) / 2f;
        var min = new Vector3(-CartonSpace.Interior.X / 2f, CartonSpace.Floor, -CartonSpace.Interior.Z / 2f)
                  - Vector3.One * tolerance;
        var max = new Vector3(CartonSpace.Interior.X / 2f, CartonSpace.Floor + CartonSpace.Interior.Y,
            CartonSpace.Interior.Z / 2f) + Vector3.One * tolerance;
        var low = pose.Origin - reach;
        var high = pose.Origin + reach;
        return low.X >= min.X && low.Y >= min.Y && low.Z >= min.Z && high.X <= max.X && high.Y <= max.Y
               && high.Z <= max.Z;
    }

    [TestCase]
    public static void AnEmptyBoxShowsNothing()
    {
        AssertThat(CartonViewPlan.Of(Packed()).Count).IsEqual(0);
    }

    [TestCase]
    public static void ABoxOf512CardsShowsFourStacksAsTallAsTheirCardsInsideItsWalls()
    {
        var cards = Enumerable.Range(0, 512).Select(i => (StoredItem)new StoredCard(null, i, null)).ToArray();

        var entries = CartonViewPlan.Of(Packed(cards));

        AssertThat(entries.Count).IsEqual(4);
        AssertThat(entries.All(entry => entry.ScenePath == null)).IsTrue();
        AssertThat(entries.Sum(entry => entry.Size.Y)).IsEqualApprox(512 * ItemShapes.Size(ItemShape.Card).Y, 0.001f);
        foreach (var entry in entries)
            AssertThat(InsideTheWalls(entry.Pose, entry.Size)).IsTrue();
    }

    [TestCase]
    public static void EachContainerIsACopyOfItsSceneAndEachRunOfCardsOneBlockInThePackersOrder()
    {
        var contents = Packed(
            new StoredContainer(PackScene, CardContainerKind.Pack, 1, null),
            new StoredCard(null, 1, null),
            new StoredCard(null, 2, null),
            new StoredContainer(BoosterScene, CardContainerKind.Booster, 2, null));

        var entries = CartonViewPlan.Of(contents);

        AssertThat(entries.Select(entry => entry.ScenePath).ToArray()).ContainsExactly(PackScene, null, BoosterScene);
    }

    [TestCase]
    public static void ABlockIsAsTallAsTheCardsInItAndStandsOnTheOneBelow()
    {
        var contents = Packed(new StoredCard(null, 1, null), new StoredCard(null, 2, null));

        var block = CartonViewPlan.Of(contents).Single();

        var card = ItemShapes.Size(ItemShape.Card);
        AssertThat(block.Size.Y).IsEqualApprox(2 * card.Y, 0.0001f);
        AssertThat(block.Size.X).IsEqual(card.X);
        AssertThat(block.Pose.Origin.Y).IsEqualApprox(CartonSpace.Floor + card.Y, 0.0001f);
    }

    [TestCase]
    public static void AContainerIsLoweredByHalfItsHeightFromTheCentreOfItsCell()
    {
        var contents = Packed(new StoredContainer(BoosterScene, CardContainerKind.Booster, 2, null));
        var placed = contents.Placed[0];

        var entry = CartonViewPlan.Of(contents).Single();

        var basis = CartonViewPlan.BasisOf(placed.Pose);
        var halfHeight = new Vector3(0f, ItemShapes.Size(ItemShape.Booster).Y / 2f, 0f);
        AssertThat(entry.Pose.Origin).IsEqual(CartonSpace.CenterOf(placed) - basis * halfHeight);
        AssertThat(entry.Pose.Basis).IsEqual(basis);
    }

    [TestCase]
    public static void ARotationTurnsAFlatItemIntoItsPose()
    {
        AssertThat(CartonViewPlan.BasisOf(ItemPose.Flat)).IsEqual(Basis.Identity);
        AssertThat(CartonViewPlan.BasisOf(ItemPose.Turned) * Vector3.Right)
            .IsEqualApprox(Vector3.Forward, Vector3.One * 1e-5f);
        AssertThat(CartonViewPlan.BasisOf(ItemPose.OnEnd) * Vector3.Back)
            .IsEqualApprox(Vector3.Up, Vector3.One * 1e-5f);
        AssertThat(CartonViewPlan.BasisOf(ItemPose.OnEndTurned) * Vector3.Back)
            .IsEqualApprox(Vector3.Up, Vector3.One * 1e-5f);
    }
}
