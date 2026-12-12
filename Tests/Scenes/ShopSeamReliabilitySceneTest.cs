using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Odd states of the backoffice wall seam in the shop scene: one crossing only, dropping the card closes
/// the seam, a player pressed against the wall still crosses, and a blocked landing is refused.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopSeamReliabilitySceneTest
{

    private ShopSeamRig _rig = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _rig = await ShopSeamRig.Create();
    }

    [AfterTest]
    public static void Teardown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public async Task CrossingOnceDoesNotTeleportAgainAndTheSeamCloses()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.InTheDoorway);
        await ShopSeamRig.Settle();
        await ShopSeamRig.Settle();

        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Hidden);
    }

    [TestCase]
    public async Task DroppingTheCardWhileTheSeamIsOpenClosesIt()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        var card = await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.NearTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);

        await _rig.Drop(card);

        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Hidden);
    }

    [TestCase]
    public async Task PlayerWalkingIntoTheOpenGapReachesThePlaneAndCrosses()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.NearTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);

        // The wall's collision is open at the doorway, so the capsule is carried right up to the plane, which is
        // 2.4 m further on, and the doorway moves the player at that moment.
        var plane = _rig.Seam.GlobalPosition.Z;
        var walked = _rig.Player.MoveAndCollide(new Vector3(0f, 0f, plane - _rig.Player.GlobalPosition.Z - 0.05f));
        await ShopSeamRig.Settle();

        AssertBool(walked == null).IsTrue();
        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
    }

    [TestCase]
    public async Task DroppingTheSpecialCardOfAMixedHandClosesTheSeam()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        var special = await _rig.Hold(ShopSeamRig.Special());
        await _rig.Hold(new CardSignature());
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Glowing);

        await _rig.Drop(special);

        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Hidden);
    }

    [TestCase]
    public async Task BlockedLandingRefusesTheCrossingAndKeepsThePlayerInTheShop()
    {
        var blocker = new StaticBody3D { Position = _rig.WorkshopEntry.GlobalPosition };
        blocker.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 6f, 4f) } });
        _rig.Shop.AddChild(blocker);
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.InTheDoorway);

        AssertThat(_rig.Seam.CrossingCount).IsEqual(0);
        AssertBool(_rig.Player.GlobalPosition.X < 20f).IsTrue();
    }
}
