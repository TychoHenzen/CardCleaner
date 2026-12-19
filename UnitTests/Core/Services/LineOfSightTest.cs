using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Core.Services;

[TestSuite]
public class LineOfSightTest
{
    private static readonly Vector2 From = new(8f, 8f);
    private static readonly Vector2 To = new(40f, 8f);

    private ISightProbe _probe = null!;
    private IMapData _map = null!;
    private LineOfSight _sight = null!;

    [BeforeTest]
    public void Setup()
    {
        _probe = Substitute.For<ISightProbe>();
        _map = Substitute.For<IMapData>();
        _map.GetCellCenter(1).Returns(From);
        _map.GetCellCenter(2).Returns(To);
        _sight = new LineOfSight(_probe);
    }

    [TestCase]
    public void ACellSeesItselfWithoutACast()
    {
        Assertions.AssertBool(_sight.CanSee(1, 1, _map)).IsTrue();

        _probe.DidNotReceiveWithAnyArgs().Cast(default, default);
    }

    [TestCase]
    public void ASamePositionIsVisibleWithoutACast()
    {
        Assertions.AssertBool(_sight.CanSee(From, From, _map)).IsTrue();

        _probe.DidNotReceiveWithAnyArgs().Cast(default, default);
    }

    [TestCase]
    public void CellsSeeEachOtherThroughTheirCentres()
    {
        _probe.Cast(From, To).Returns((SightHit?)null);

        Assertions.AssertBool(_sight.CanSee(1, 2, _map)).IsTrue();

        _probe.Received(1).Cast(From, To);
    }

    [TestCase]
    public void AnOpaqueShapeInTheWayBlocksTheView()
    {
        var wall = new SightHit(7, 0);
        _probe.Cast(From, To).Returns(wall);
        _probe.ShapeContains(wall, To).Returns(false);

        Assertions.AssertBool(_sight.CanSee(From, To, _map)).IsFalse();
    }

    [TestCase]
    public void AHitOnTheTargetsOwnShapeDoesNotBlock()
    {
        var target = new SightHit(7, 1);
        _probe.Cast(From, To).Returns(target);
        _probe.ShapeContains(target, To).Returns(true);

        Assertions.AssertBool(_sight.CanSee(From, To, _map)).IsTrue();
    }
}
