using CardCleaner.Scripts.Features.Conveyor.Models;
using Godot;

namespace CardCleaner.Tests.Features.Conveyor;

/// <summary>The velocity the belt gives a card.</summary>
[TestSuite]
public class ConveyorDriveTest
{
    [TestCase]
    public void TheCardMovesAtTheBeltSpeedTowardTheMarkerAimedSlightlyHigh()
    {
        var velocity = ConveyorDrive.Velocity(new Vector3(1f, 2f, 3f), new Vector3(1f, 1.9f, 7f), 2f);

        AssertBool(velocity.IsEqualApprox(new Vector3(0f, 0f, 2f))).IsTrue();
    }

    [TestCase]
    public void ACardOnTheMarkerIsLiftedAtTheBeltSpeed()
    {
        var velocity = ConveyorDrive.Velocity(Vector3.One, Vector3.One, 3f);

        AssertBool(velocity.IsEqualApprox(new Vector3(0f, 3f, 0f))).IsTrue();
    }
}
