using CardCleaner.Scripts.Features.Conveyor.Components;
using Godot;

namespace CardCleaner.Tests.Features.Conveyor.Components;

[TestSuite]
[RequireGodotRuntime]
public class ConveyorBeltTest
{
    private ConveyorBelt _conveyorBelt = null!;

    [BeforeTest]
    public void Setup()
    {
        _conveyorBelt = new ConveyorBelt
        {
            Speed = 5.0f,
            LateralOffsetRange = 1.0f
        };
        Assertions.AddNode(_conveyorBelt);
    }

    [TestCase]
    public void DefaultProperties_AreReasonable()
    {
        // Arrange
        var defaultBelt = new ConveyorBelt();
        Assertions.AddNode(defaultBelt);

        // Assert - Default speed should be reasonable
        Assertions.AssertFloat(defaultBelt.Speed).IsEqual(5.0f);
        Assertions.AssertFloat(defaultBelt.LateralOffsetRange).IsEqual(1.0f);
    }

    [TestCase]
    public void Properties_CanBeModified()
    {
        // Act
        _conveyorBelt.Speed = 10.0f;
        _conveyorBelt.LateralOffsetRange = 2.0f;

        // Assert
        Assertions.AssertFloat(_conveyorBelt.Speed).IsEqual(10.0f);
        Assertions.AssertFloat(_conveyorBelt.LateralOffsetRange).IsEqual(2.0f);
    }

    [TestCase]
    public void Speed_AcceptsValidRange()
    {
        // Act & Assert - Test various speed values
        _conveyorBelt.Speed = 0.1f;
        Assertions.AssertFloat(_conveyorBelt.Speed).IsEqual(0.1f);

        _conveyorBelt.Speed = 20.0f;
        Assertions.AssertFloat(_conveyorBelt.Speed).IsEqual(20.0f);

        _conveyorBelt.Speed = 0.0f;
        Assertions.AssertFloat(_conveyorBelt.Speed).IsEqual(0.0f);
    }

    [TestCase]
    public void A_card_in_the_detection_area_is_driven_at_the_marker()
    {
        var belt = new ConveyorBelt { Speed = 2f };
        var area = new Area3D();
        area.AddChild(new CollisionShape3D { Name = "CollisionShape3D", Shape = new BoxShape3D() });
        var marker = new Node3D { Position = new Vector3(0f, -0.1f, 4f) };
        belt.AddChild(area);
        belt.AddChild(marker);
        belt.DetectionArea = area;
        belt.DestinationMarker = marker;
        var card = new RigidBody3D { Freeze = true };
        Assertions.AddNode(belt);
        Assertions.AddNode(card);
        area.EmitSignal(Area3D.SignalName.BodyEntered, card);

        belt._PhysicsProcess(0.016);

        Assertions.AssertVector(card.LinearVelocity).IsEqualApprox(new Vector3(0f, 0f, 2f), Vector3.One * 0.001f);
    }

    [TestCase]
    public void PhysicsProcess_WithoutSetup_DoesNotThrow()
    {
        // Act & Assert - Should not throw when called without proper setup
        _conveyorBelt._PhysicsProcess(0.016);

        Assertions.AssertThat(_conveyorBelt).IsNotNull();
    }
}