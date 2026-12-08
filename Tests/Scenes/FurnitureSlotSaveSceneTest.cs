using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Scripts.Features.Shop.Furniture;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using Saveable;
using Saveable.Extensions;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     Furniture through the real save path of the shop: the shop tree is written to a slot file by
///     <see cref="GameSaveService" /> (an in-memory file system) and loaded back with the shelf removed, so the
///     furniture record, the slot envelope and the tree loader are all in the round trip. A slot whose furniture list
///     cannot be read fails to load, so it is not written over and the shop keeps its starting furniture.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class FurnitureSlotSaveSceneTest
{
    private const string RegionPath = "World/Navigation";
    private const string ControllerPath = "Services/FurniturePlacement";
    private const string FurnitureRootPath = "World/Furniture";
    private const string BoxScenePath = "res://Scenes/Shop/Items/ShelfBox.tscn";
    private const int SettleFrames = 10;
    private const double ShortAutosaveSeconds = 0.05;

    private SceneTree _tree = null!;
    private Node? _previousScene;
    private Node3D _shop = null!;
    private ShopNavigationRegion _region = null!;
    private FurniturePlacementController _controller = null!;
    private GameSaveService _saves = null!;
    private Node3D _furnitureRoot = null!;
    private InMemorySlotFileSystem _files = null!;
    private string _slotFile = null!;

    // The shop's starting furniture, standing under the furniture root before a case places a piece.
    private int _standing;

    [BeforeTest]
    public async Task Setup()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _previousScene = _tree.CurrentScene;
        _shop = ShopOrderingRig.LoadShopWithServices();

        _files = new InMemorySlotFileSystem();
        var slots = new ActiveSaveSlot();
        if (!SaveSlotName.TryCreate("furniture", out var slot, out var reason))
            throw new InvalidOperationException(reason);
        slots.Activate(slot);
        _slotFile = SaveSlotLayout.FileFor(slot);

        _saves = _shop.GetNode<GameSaveService>("Services/GameSaveService");
        TestServices.Container.RegisterSingleton<IActiveSaveSlot>(slots);
        TestServices.Container.RegisterSingleton<ISlotFileSystem>(_files);
        TestServices.Container.RegisterSingleton<SlotStore>(new SlotStore(_files));
        TestServices.Container.RegisterSingleton<ISaveGameCommand>(_saves);

        _region = _shop.GetNode<ShopNavigationRegion>(RegionPath);
        _controller = _shop.GetNode<FurniturePlacementController>(ControllerPath);
        // Inject before the shop enters the tree, so the controller's _Ready finds its resolver.
        TestServices.Inject(_controller);
        // The placement is not what is under test, so the cases set the pose with AimAt.
        _controller.AimOverride = true;

        uint regionBefore = NavigationServer3D.RegionGetIterationId(_region.GetRid());
        AddNode(_shop, autoFree: false);
        _tree.CurrentScene = _shop;
        _furnitureRoot = _shop.GetNode<Node3D>(FurnitureRootPath);
        _standing = _furnitureRoot.GetChildCount();
        await ShopNavigationRig.WaitForBakeSync(_region, regionBefore);
    }

    [AfterTest]
    public void Teardown()
    {
        _controller.Cancel();
        _tree.CurrentScene = _previousScene;
        _shop.Free();
        ShopPauseRig.Teardown();
    }

    [TestCase]
    public async Task APlacedShelfComesBackFromTheSlotFile()
    {
        var placed = await PlaceShelf(4f, 8f);
        AssertBool(_saves.ManualSave()).IsTrue();
        _furnitureRoot.RemoveChild(placed);
        placed.Free();

        _saves.LoadGame();
        await Settle();

        AssertInt(_furnitureRoot.GetChildCount()).IsEqual(_standing + 1);
        var restored = (PlacedFurniture)_furnitureRoot.GetChild(_standing);
        AssertString(restored.Item!.Id).IsEqual("shelf_unit");
        AssertBool(restored.Pose.X == 4f && restored.Pose.Z == 8f && restored.Pose.QuarterTurns == 0).IsTrue();
    }

    [TestCase]
    public async Task AnUnopenedBoxComesBackFromTheSlotFile()
    {
        var box = NewBox();
        box.GlobalPosition = new Vector3(3f, 0.5f, 9f);
        AssertBool(_saves.ManualSave()).IsTrue();
        box.GetParent().RemoveChild(box);
        box.Free();

        _saves.LoadGame();
        await Settle();

        var boxes = _tree.GetNodesInGroup(FurnitureBox.GroupName).OfType<FurnitureBox>().ToList();
        AssertInt(boxes.Count).IsEqual(1);
        AssertBool(boxes[0].GlobalPosition.X == 3f && boxes[0].GlobalPosition.Z == 9f).IsTrue();
    }

    [TestCase]
    public async Task ASaveDuringAMoveComesBackAsOneShelfAtItsOldPose()
    {
        var placed = await PlaceShelf(4f, 8f);
        AssertBool(_controller.BeginMove(placed)).IsTrue();
        _controller.AimAt(4f, 6f);
        AssertBool(_saves.ManualSave()).IsTrue();

        _saves.LoadGame();
        await Settle();
        // The load freed the carried piece; the cancel must cope with that and leave the restored shelf alone.
        _controller.Cancel();

        AssertInt(_furnitureRoot.GetChildCount()).IsEqual(_standing + 1);
        var restored = (PlacedFurniture)_furnitureRoot.GetChild(_standing);
        AssertBool(restored.IsCarried).IsFalse();
        AssertBool(restored.Pose.X == 4f && restored.Pose.Z == 8f).IsTrue();
    }

    [TestCase]
    public async Task AnUnreadableFurnitureListSurvivesTheNextAutosave()
    {
        var damaged = SaveWithAnUnreadableFurnitureList();
        var sink = new RecordingLog();
        var previous = ILog.Sink;
        ILog.Sink = sink;
        try
        {
            _saves.LoadGame();
            await NextAutosave();

            AssertString(_files.Peek(_slotFile)!).IsEqual(damaged);
            AssertBool(sink.Errors.Any(error => error.Contains("Furniture save is unreadable"))).IsTrue();
            AssertBool(sink.Warnings.Any(warning => warning.Contains("was not saved"))).IsTrue();
            AssertBool(_saves.ManualSave()).IsFalse();
        }
        finally
        {
            ILog.Sink = previous;
        }
    }

    [TestCase]
    public async Task TheStartingFurnitureStandsAfterAnUnreadableFurnitureList()
    {
        var starting = StandingPoses();
        AssertInt(starting.Count).IsGreater(0);
        SaveWithAnUnreadableFurnitureList();

        _saves.LoadGame();
        await Settle();

        var standing = StandingPoses();
        AssertInt(standing.Count).IsEqual(starting.Count);
        foreach (var (piece, pose) in starting)
        {
            AssertBool(standing.TryGetValue(piece, out var now) && now == pose)
                .OverrideFailureMessage($"a starting piece at {pose.Origin} no longer stands there")
                .IsTrue();
        }
    }

    // The furniture standing under the furniture root, each piece with where it stands.
    private Dictionary<PlacedFurniture, Transform3D> StandingPoses() =>
        _furnitureRoot.GetChildren().OfType<PlacedFurniture>().ToDictionary(piece => piece, piece => piece.Transform);

    /// <summary>
    ///     Writes a slot of the shop as it stands, then replaces its furniture list with text that is no list. Returns
    ///     the slot file's new text.
    /// </summary>
    private string SaveWithAnUnreadableFurnitureList()
    {
        AssertBool(_saves.ManualSave()).IsTrue();
        var payload = SaveEnvelope.Read(_files.Peek(_slotFile)).Envelope!.Payload;
        var tree = SaveExtension.DeserializeObject<TreeSave>(payload)!;
        tree.GetCollection("furniture")!.SetOrAddProperty(FurnitureSaveService.RecordsKey, "not a list");
        var damaged = SaveEnvelope.Write(SaveExtension.SerializeObject(tree), DateTime.UtcNow);
        _files.Seed(_slotFile, damaged);
        return damaged;
    }

    // The shop's own autosave timer, restarted short so the case does not wait out the scene's interval. Its handler
    // was connected before this await, so the save has run when it returns.
    private async Task NextAutosave()
    {
        var timer = _saves.GetChildren().OfType<Timer>().Single();
        timer.Start(ShortAutosaveSeconds);
        await _saves.ToSignal(timer, Timer.SignalName.Timeout);
    }

    private async Task<PlacedFurniture> PlaceShelf(float x, float z)
    {
        _controller.Begin(NewBox());
        _controller.AimAt(x, z);
        uint before = NavigationServer3D.RegionGetIterationId(_region.GetRid());
        AssertBool(_controller.Confirm()).IsTrue();
        await ShopNavigationRig.WaitForBakeSync(_region, before);
        await Settle();
        return (PlacedFurniture)_furnitureRoot.GetChild(_furnitureRoot.GetChildCount() - 1);
    }

    /// <summary>Instances a shelf box, injects its services and adds it under the shop's World node.</summary>
    private FurnitureBox NewBox()
    {
        var box = GD.Load<PackedScene>(BoxScenePath).Instantiate<FurnitureBox>();
        TestServices.Inject(box);
        _shop.GetNode("World").AddChild(box);
        return box;
    }

    private static Task Settle() => BoundedWait.SyncPhysicsFrames(SettleFrames);
}
