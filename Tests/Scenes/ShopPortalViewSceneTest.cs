using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// The open doorways show the other area live (#685): the backoffice seam shows the workshop's cabinet room, the
/// way back shows the backoffice spot the player lands on, and the picture is taken from where the player's eye will
/// be after crossing.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopPortalViewSceneTest
{
    // Half a metre to the east.
    private static readonly Vector3 HalfAMetreEast = new(0.5f, 0f, 0f);

    private ShopSeamRig _rig = null!;
    private WallSeam _return = null!;
    private Node3D _workshop = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _rig = await ShopSeamRig.Create();
        _workshop = _rig.Shop.GetNode<Node3D>("World/Workshop");
        _return = _workshop.GetNode<WallSeam>("ReturnSeam");
    }

    [AfterTest]
    public void Teardown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public async Task AGlowingSeamShowsNothingThroughIt()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        await _rig.Hold(ShopSeamRig.Special());
        await BoundedWait.ProcessFrames(2);

        AssertBool(ShopSeamRig.View(_rig.Seam).Rendering).IsFalse();
        AssertBool(_rig.Seam.Door!.Visible).IsFalse();
    }

    [TestCase]
    public async Task TheOpenBackofficeDoorwayShowsTheWorkshopCabinetRoomFromThePlayersEye()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        var view = ShopSeamRig.View(_rig.Seam);

        AssertShowsLivePicture(_rig.Seam);
        // The picture's camera stands in the cabinet room, where the player's eye will be once across.
        var inWorkshop = _workshop.ToLocal(view.Camera!.GlobalPosition);
        AssertBool(Mathf.Abs(inWorkshop.X) < 5.8f && Mathf.Abs(inWorkshop.Z) < 5.8f).IsTrue();
        ShopSeamRig.AssertNear(view.Camera.GlobalTransform, _rig.EyeAcross(_rig.Seam));
    }

    [TestCase]
    public async Task TheBackofficeDoorwayPictureShiftsAsThePlayerMoves()
    {
        await _rig.OpenTheSeam(ShopSeamRig.InFrontOfTheSeam);
        var before = ShopSeamRig.View(_rig.Seam).Camera!.GlobalPosition;

        await _rig.MovePlayer(_rig.Player.GlobalPosition + HalfAMetreEast);
        await BoundedWait.ProcessFrames(2);

        AssertBool(ShopSeamRig.View(_rig.Seam).Rendering).IsTrue();
        ShopSeamRig.AssertNear(ShopSeamRig.View(_rig.Seam).Camera.GlobalPosition - before, HalfAMetreEast);
    }

    [TestCase]
    public async Task TheWayBackShowsTheBackofficeSpotThePlayerLandsOn()
    {
        await _rig.FaceTheReturn(ShopSeamRig.InFrontOfTheReturn);
        var view = ShopSeamRig.View(_return);

        AssertShowsLivePicture(_return);
        var zone = _rig.Shop.GetNode<Area3D>("World/BackofficeZone");
        var inZone = zone.ToLocal(view.Camera!.GlobalPosition);
        AssertBool(Mathf.Abs(inZone.X) < 4f && Mathf.Abs(inZone.Y) < 2f && Mathf.Abs(inZone.Z) < 4f).IsTrue();
        ShopSeamRig.AssertNear(view.Camera.GlobalTransform, _rig.EyeAcross(_return));

        var before = view.Camera.GlobalPosition;
        await _rig.MovePlayer(_rig.Player.GlobalPosition + HalfAMetreEast);
        await BoundedWait.ProcessFrames(2);

        // Facing the other way, the shop side's picture moves the same half metre the player stepped.
        ShopSeamRig.AssertNear(view.Camera.GlobalPosition - before, HalfAMetreEast);
    }

    private static void AssertShowsLivePicture(WallSeam doorway)
    {
        var view = ShopSeamRig.View(doorway);
        AssertBool(view.Rendering).IsTrue();
        AssertThat(view.Picture!.RenderTargetUpdateMode).IsEqual(SubViewport.UpdateMode.Always);
        AssertBool(view.Surface!.IsVisibleInTree()).IsTrue();
        var shown = ((ShaderMaterial)view.Surface.MaterialOverride)
            .GetShaderParameter(DoorwayView.TextureParameter).As<Texture2D>();
        AssertThat(shown.GetRid()).IsEqual(view.Picture.GetTexture().GetRid());
    }

}
