using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Pause.Controllers;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Tests.Scenes;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using Saveable;
using Saveable.Extensions;

namespace CardCleaner.Tests.Features.SaveSlots.Services.SaveGame;

/// <summary>
///     The shop's last save holds every loose item, also those a load put under the scene root, which leave the tree
///     before the save service does (#550): Quit to menu saves before the scene changes, closing the window saves on
///     its close request, and leaving the tree saves nothing. The slot files live in an in-memory file system.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopLeaveSaveTest
{
    private const ulong BoosterSeed = 5501;
    private const ulong BoosterBoxSeed = 5502;

    private SceneTree _tree = null!;
    private Node? _previousScene;
    private Node3D _shop = null!;
    private GameSaveService _saves = null!;
    private InMemorySlotFileSystem _files = null!;
    private SaveSlotName _slot;

    [BeforeTest]
    public async Task Setup()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _previousScene = _tree.CurrentScene;
        _shop = ShopOrderingRig.LoadShopWithServices();

        _files = new InMemorySlotFileSystem();
        var slots = new ActiveSaveSlot();
        if (!SaveSlotName.TryCreate("a", out _slot, out var reason))
            throw new InvalidOperationException(reason);
        slots.Activate(_slot);

        _saves = _shop.GetNode<GameSaveService>("Services/GameSaveService");
        TestServices.Container.RegisterSingleton<IActiveSaveSlot>(slots);
        TestServices.Container.RegisterSingleton<ISlotFileSystem>(_files);
        TestServices.Container.RegisterSingleton<SlotStore>(new SlotStore(_files));
        TestServices.Container.RegisterSingleton<ISaveGameCommand>(_saves);

        AddNode(_shop, autoFree: false);
        _tree.CurrentScene = _shop;
        await ShopPauseRig.SettleAsync();
    }

    [AfterTest]
    public void Teardown()
    {
        _tree.CurrentScene = _previousScene;
        // A case that left the tree has freed the shop already.
        if (GodotObject.IsInstanceValid(_shop))
            _shop.Free();
        ShopPauseRig.Teardown();
    }

    [TestCase]
    public async Task QuitToMenuAfterALoadKeepsTheLooseItemsInTheSlot()
    {
        await LoadASaveWithFourLooseItems();
        var pause = _shop.GetNode<PauseController>("Pause");
        pause.ChangeScene = _ => LeaveTheTree();
        pause._UnhandledInput(ShopPauseRig.EscapeEvent());

        _shop.GetNode<Button>("Pause/PauseMenu/Panel/QuitToMenuButton").EmitSignal(BaseButton.SignalName.Pressed);

        AssertBool(_shop.IsInsideTree()).IsFalse();
        AssertTheSlotHoldsTheFourLooseItems();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task ClosingTheWindowSavesTheLooseItemsAndLeavingWritesNothing()
    {
        await LoadASaveWithFourLooseItems();
        var emptySave = SaveExtension.SerializeObject(new TreeSave());
        _files.Seed(SaveSlotLayout.FileFor(_slot), SaveEnvelope.Write(emptySave, DateTime.UtcNow));

        // Godot sends the close request to every node of the window before the game quits.
        _shop.PropagateNotification((int)Node.NotificationWMCloseRequest);
        AssertTheSlotHoldsTheFourLooseItems();
        var writes = _files.WriteCalls;
        LeaveTheTree();

        AssertThat(_files.WriteCalls).IsEqual(writes);
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public async Task LeavingWithNoCurrentSceneThrowsNothingAndWritesNothing()
    {
        _tree.CurrentScene = null;

        _saves._ExitTree();
        LeaveTheTree();

        AssertThat(_files.WriteCalls).IsEqual(0);
        AssertBool(_files.Exists(SaveSlotLayout.FileFor(_slot))).IsFalse();
        await BoundedWait.ForQueuedFrees();
    }

    // A booster, a booster box, a deck and a pile on the storefront floor are saved, and the load puts all four under
    // the scene root, which leaves the tree before the save service does. The load's deferred steps (the hand) run
    // while the shop is still in the tree.
    private async Task LoadASaveWithFourLooseItems()
    {
        var world = _shop.GetNode<Node3D>("World");
        Place(world, SealedContainer("res://Scenes/Shop/Items/Booster.tscn", BoosterSeed), new Vector3(4f, 0.3f, 6f));
        Place(world, SealedContainer("res://Scenes/Shop/Items/Pack.tscn", BoosterBoxSeed), new Vector3(5f, 0.3f, 6f));
        Place(world, Bundle(CardBundleKind.Deck), new Vector3(6f, 0.3f, 4f));
        Place(world, Bundle(CardBundleKind.Pile), new Vector3(8f, 0.3f, 4f));
        AssertBool(_saves.ManualSave()).IsTrue();

        _saves.LoadGame();
        await SaveWorld.TwoFrames();

        AssertThat(_shop.GetChildren().Count(child => child is CardContainer or CardBundle)).IsEqual(4);
    }

    private void AssertTheSlotHoldsTheFourLooseItems()
    {
        var save = SaveExtension.DeserializeObject<TreeSave>(new SlotStore(_files).Load(_slot).Envelope!.Payload)!;
        AssertBool(save.TryGetCollection("game_save_service", out var game)).IsTrue();
        AssertBool(game!.TryGetProperty<List<object>>("containers", out var containers)).IsTrue();
        AssertBool(game.TryGetProperty<List<object>>("bundles", out var bundles)).IsTrue();
        var seeds = ContainerRecords.Parse(containers!).Select(container => container.Seed).Order().ToArray();
        AssertThat(seeds).IsEqual(new ulong?[] { BoosterSeed, BoosterBoxSeed });
        var kinds = BundleRecords.Parse(bundles!).Select(bundle => bundle.Kind).Order().ToArray();
        AssertThat(kinds).IsEqual(new[] { CardBundleKind.Deck, CardBundleKind.Pile });
    }

    private static CardContainer SealedContainer(string scene, ulong seed)
    {
        var container = GD.Load<PackedScene>(scene).Instantiate<CardContainer>();
        container.ContentSeed = seed;
        return container;
    }

    private static CardBundle Bundle(CardBundleKind kind) =>
        CardBundle.Create(kind, new[] { new StoredCard(null, 1, null), new StoredCard(null, 2, null) });

    private static void Place(Node3D world, Node3D item, Vector3 position)
    {
        world.AddChild(item);
        item.GlobalPosition = position;
    }

    // What ChangeSceneToFile does to the current scene: it takes the scene out of the tree at once and frees it
    // later. A case that leaves awaits that free as its last line, so the run counts no orphan node.
    private void LeaveTheTree()
    {
        _shop.GetParent().RemoveChild(_shop);
        _shop.QueueFree();
    }
}
