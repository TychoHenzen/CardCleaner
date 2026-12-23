using CardCleaner.Scripts.Features.Shop.Furniture;

namespace CardCleaner.Tests.Features.Shop.Furniture;

/// <summary>The boxes of the physics check and of the collider, and the yaw of a turned piece.</summary>
[TestSuite]
public class FurnitureVolumeTest
{
    private const float Tolerance = 0.0001f;
    private static readonly FurnitureFootprint Shelf = new(2f, 1f);

    [TestCase]
    public static void AStandingColliderFillsTheFootprintCentredOnTheOriginOnTheFloor()
    {
        var volume = FurnitureVolume.Standing(2f, 1.5f, 1f);

        AssertThat(volume).IsEqual(new FurnitureVolume(2f, 1.5f, 1f, 0f, 0.75f, 0f));
    }

    [TestCase]
    public static void TheProbeIsShrunkAndStartsAboveTheFloor()
    {
        var volume = FurnitureVolume.Probe(Shelf, 1.5f, new FurniturePose(8f, 6f, 0));

        AssertFloat(volume.Width).IsEqualApprox(1.9f, Tolerance);
        AssertFloat(volume.Depth).IsEqualApprox(0.9f, Tolerance);
        AssertFloat(volume.Height).IsEqualApprox(1.4f, Tolerance);
        AssertFloat(volume.CentreY).IsEqualApprox(0.05f + 0.7f, Tolerance);
        AssertFloat(volume.CentreX).IsEqualApprox(8f, Tolerance);
        AssertFloat(volume.CentreZ).IsEqualApprox(6f, Tolerance);
    }

    [TestCase]
    public static void AQuarterTurnSwapsTheProbeWidthAndDepth()
    {
        var volume = FurnitureVolume.Probe(Shelf, 1.5f, new FurniturePose(8f, 6f, 1));

        AssertFloat(volume.Width).IsEqualApprox(0.9f, Tolerance);
        AssertFloat(volume.Depth).IsEqualApprox(1.9f, Tolerance);
    }

    [TestCase]
    public static void AQuarterTurnYawsByAQuarterCircle()
    {
        AssertFloat(FurniturePlacementModel.Yaw(1)).IsEqualApprox(1.5707964f, Tolerance);
        AssertFloat(FurniturePlacementModel.Yaw(0)).IsEqualApprox(0f, Tolerance);
    }

    [TestCase]
    public static void TheYawOfEveryQuarterTurnReadsBackAsThatTurn()
    {
        for (var turns = 0; turns < 4; turns++)
            AssertThat(FurniturePlacementModel.TurnsOfYaw(FurniturePlacementModel.Yaw(turns))).IsEqual(turns);
    }

    [TestCase]
    public static void ANegativeYawWrapsIntoZeroToThree()
    {
        AssertThat(FurniturePlacementModel.TurnsOfYaw(-1.5707964f)).IsEqual(3);
    }
}
