using System;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Pause.Controllers;
using CardCleaner.Scripts.Features.Portal.Models;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Once the player has walked through the backoffice seam into the workshop on a save, the seam no longer needs a
/// special card (#686): it still glows only in the backoffice, opens as the player comes near and lets them through,
/// so a card left in the workshop cannot lock them out, and the first trip is saved with the slot. Coming back
/// through the workshop's way back alone does not count. The slot files live in an in-memory file system.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopSeamPassageSceneTest
{
    private SceneTree _tree = null!;
    private Node? _previousScene;
    private InMemorySlotFileSystem _files = null!;
    private SaveSlotName _slot;
    private ShopSeamRig _rig = null!;

    [BeforeTest]
    public async Task Setup()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _previousScene = _tree.CurrentScene;
        _files = new InMemorySlotFileSystem();
        if (!SaveSlotName.TryCreate("alpha", out _slot, out var reason))
            throw new InvalidOperationException(reason);
        _rig = await ShopSeamRig.OpenOnSlot(_files, _slot);
    }

    [AfterTest]
    public void Teardown()
    {
        _tree.CurrentScene = _previousScene;
        // The reload case has replaced the first shop with a second one already.
        if (GodotObject.IsInstanceValid(_rig.Shop))
            _rig.Shop.Free();
        ShopPauseRig.Teardown();
    }

    [TestCase]
    public async Task TheCardLeftInTheWorkshopDoesNotLockThePlayerOut()
    {
        await CrossWithASpecialCardAndLeaveItInTheWorkshop();
        await _rig.WalkBackThroughTheReturn();
        AssertThat(_rig.ReturnSeam.CrossingCount).IsEqual(1);
        AssertBool(_rig.Shop.GetNode<Area3D>("World/BackofficeZone").OverlapsBody(_rig.Player)).IsTrue();
        AssertThat(_rig.Hand.Cards.Count).IsEqual(0);

        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Glowing);
        AssertBool(_rig.Seam.Glow!.Visible).IsTrue();

        await _rig.MovePlayer(ShopSeamRig.NearTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);
        AssertBool(_rig.Seam.Door!.Visible).IsTrue();

        await _rig.MovePlayer(ShopSeamRig.InTheDoorway);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(2);
        AssertBool(_rig.Player.GlobalPosition.X > 50f).IsTrue();
    }

    [TestCase]
    public async Task AfterOneTripPuttingTheCardDownLeavesTheDoorwayOpen()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        var card = await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.InTheDoorway);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
        await _rig.WalkBackThroughTheReturn();
        await _rig.MovePlayer(ShopSeamRig.NearTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);

        await _rig.Drop(card);

        AssertThat(_rig.Hand.Cards.Count).IsEqual(0);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);
        AssertBool(_rig.Seam.Door!.Visible).IsTrue();
        await _rig.MovePlayer(ShopSeamRig.InTheDoorway);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(2);
    }

    [TestCase]
    public async Task TheFirstTripIsRememberedAfterSavingQuittingAndLoadingTheSlot()
    {
        await CrossWithASpecialCardAndLeaveItInTheWorkshop();
        var pause = _rig.Shop.GetNode<PauseController>("Pause");
        string? leftFor = null;
        pause.ChangeScene = path => leftFor = path;
        pause._UnhandledInput(ShopPauseRig.EscapeEvent());
        PressPauseButton("SaveButton");
        AssertThat(_rig.Shop.GetNode<Label>("Pause/PauseMenu/Panel/SaveStatusLabel").Text).IsEqual("Saved");
        PressPauseButton("QuitToMenuButton");
        AssertThat(leftFor).IsNotNull();

        // The main menu replaces the shop, and loading "alpha" again opens a fresh shop on the slot.
        _tree.CurrentScene = _previousScene;
        _rig.Shop.GetParent().RemoveChild(_rig.Shop);
        _rig.Shop.QueueFree();
        _rig = await ShopSeamRig.OpenOnSlot(_files, _slot);
        await ShopSeamRig.Settle();

        AssertThat(_rig.Hand.Cards.Count).IsEqual(0);
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Glowing);
        await _rig.MovePlayer(ShopSeamRig.NearTheSeam);
        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Open);
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task ComingBackThroughTheWayBackAloneDoesNotOpenTheSeamWithoutACard()
    {
        await _rig.WalkBackThroughTheReturn();
        AssertThat(_rig.ReturnSeam.CrossingCount).IsEqual(1);
        AssertBool(_rig.Shop.GetNode<Area3D>("World/BackofficeZone").OverlapsBody(_rig.Player)).IsTrue();

        await _rig.MovePlayer(ShopSeamRig.NearTheSeam);

        AssertThat(_rig.Seam.Phase).IsEqual(SeamPhase.Hidden);
        AssertBool(_rig.Seam.Door!.Visible).IsFalse();
    }

    // The first trip: into the backoffice with a special card, through the seam, and the card put down on the
    // workshop floor.
    private async Task CrossWithASpecialCardAndLeaveItInTheWorkshop()
    {
        await _rig.MovePlayer(ShopSeamRig.BackofficeMiddle);
        var card = await _rig.Hold(ShopSeamRig.Special());
        await _rig.MovePlayer(ShopSeamRig.InTheDoorway);
        AssertThat(_rig.Seam.CrossingCount).IsEqual(1);
        AssertBool(_rig.Player.GlobalPosition.X > 50f).IsTrue();
        await _rig.Drop(card);
        AssertThat(_rig.Hand.Cards.Count).IsEqual(0);
    }

    private void PressPauseButton(string name) =>
        _rig.Shop.GetNode<Button>($"Pause/PauseMenu/Panel/{name}").EmitSignal(BaseButton.SignalName.Pressed);
}
