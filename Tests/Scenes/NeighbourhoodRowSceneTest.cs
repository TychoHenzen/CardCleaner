using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The sides of the street: a neighbour flanks the shop on each side, and the buildings across the road stand in one
/// unbroken row between the two end barriers, so no gap lets the player slip behind them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NeighbourhoodRowSceneTest
{
    private Node3D _neighbourhood = null!;

    [BeforeTest]
    public async Task Setup()
    {
        var shop = ShopSceneServices.Instantiate();
        AddNode(shop);
        await ShopPauseRig.SettleAsync();
        _neighbourhood = SceneNodes.Require(shop, "Neighbourhood");
    }

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public void NeighboursFlankTheShopOnEachSide()
    {
        var shop = NeighbourhoodBounds.ShopAndStreet;
        var left = SceneNodes.Require(_neighbourhood, "NeighbourLeft").GlobalPosition.X;
        var right = SceneNodes.Require(_neighbourhood, "NeighbourRight").GlobalPosition.X;
        AssertThat(left < shop.Position.X)
            .OverrideFailureMessage($"NeighbourLeft x {left} is not left of the shop and street ({shop.Position.X})")
            .IsTrue();
        AssertThat(right > shop.End.X)
            .OverrideFailureMessage($"NeighbourRight x {right} is not right of the shop and street ({shop.End.X})")
            .IsTrue();
    }

    // The row of buildings across the road has no gap a player could slip through: it runs from one end barrier to
    // the other with every building touching the next.
    [TestCase]
    public void FacadesStandInOneUnbrokenRowBetweenTheEndBarriers()
    {
        var west = SceneNodes.Require(_neighbourhood, "Fences/EndBarrierWest").GlobalPosition.X;
        var east = SceneNodes.Require(_neighbourhood, "Fences/EndBarrierEast").GlobalPosition.X;
        var spans = SceneNodes.Require(_neighbourhood, "Facades").GetChildren().Cast<Node3D>()
            .Select(facade => facade.GetNode<CollisionShape3D>("Body/Shape"))
            .Select(shape => (Left: shape.GlobalPosition.X - ((BoxShape3D)shape.Shape).Size.X / 2f,
                Right: shape.GlobalPosition.X + ((BoxShape3D)shape.Shape).Size.X / 2f))
            .OrderBy(span => span.Left)
            .ToList();

        const float Seam = 0.02f;
        AssertThat(spans[0].Left <= west + Seam)
            .OverrideFailureMessage($"the first building starts at x {spans[0].Left}, the west barrier is at {west}")
            .IsTrue();
        AssertThat(spans[^1].Right >= east - Seam)
            .OverrideFailureMessage($"the last building ends at x {spans[^1].Right}, the east barrier is at {east}")
            .IsTrue();
        for (var i = 1; i < spans.Count; i++)
        {
            AssertThat(spans[i].Left - spans[i - 1].Right <= Seam)
                .OverrideFailureMessage($"a gap of {spans[i].Left - spans[i - 1].Right} m opens before building {i}")
                .IsTrue();
        }
    }
}
