using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Tests.Features.SaveSlots.Services;
using CardCleaner.Tests.TestUtilities;
using Godot;
using NSubstitute;
using Saveable;

namespace CardCleaner.Tests.Features.SaveSlots;

/// <summary>
///     Saves the player's hand through the save service into an in-memory slot and loads it back: every item returns
///     to the hand in the order it was held, with the same item on top as the front, and nothing the hand held is
///     left loose in the world. A malformed hand record fails before the scene changes. Containers on the floor still
///     save in the container list.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandSaveTest
{
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";
    private const string PackScene = "res://Scenes/Shop/Items/Pack.tscn";
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    private const ulong Seed = 0x4E1DUL;
    private const int FirstCardPrice = 12;

    private static readonly CardSignature FirstSignature = new CardSignature().With(Element.Febris, 0.4f);
    private static readonly CardSignature LastSignature = new CardSignature().With(Element.Lumines, -0.7f);

    // A card, a booster and a card, turned so the booster is on top as the front (the last card at the bottom): the
    // order and the top both come back.
    [TestCase]
    public static async Task ACardABoosterAndACardComeBackInOrderWithTheBoosterOnTop()
    {
        using var rig = new Rig("HandRoundTripWorld");
        var first = rig.LooseCard(FirstSignature);
        first.ShopPrice = FirstCardPrice;
        var booster = rig.Placed(BoosterScene);
        var last = rig.LooseCard(LastSignature);
        AssertBool(rig.Hand.TryTake(first)).IsTrue();
        AssertBool(rig.Hand.TryTake(booster)).IsTrue();
        AssertBool(rig.Hand.TryTake(last)).IsTrue();
        AssertBool(rig.Hand.SetFront(1)).IsTrue();
        AssertThat(rig.Hand.Items).ContainsExactly(last, first, booster);

        await rig.SaveAndReload();

        var items = rig.Hand.Items;
        AssertThat(items.Count).IsEqual(3);
        AssertThat(rig.Hand.FrontIndex).IsEqual(2);
        var bottom = (CardController)items[0];
        var middle = (CardController)items[1];
        var held = (CardContainer)items[2];
        AssertThat(rig.Hand.Front).IsSame(held);
        AssertBool(bottom.Signature.Elements.SequenceEqual(LastSignature.Elements)).IsTrue();
        AssertBool(middle.Signature.Elements.SequenceEqual(FirstSignature.Elements)).IsTrue();
        AssertThat(middle.ShopPrice).IsEqual(FirstCardPrice);
        AssertThat(held.Kind).IsEqual(CardContainerKind.Booster);
        AssertThat(held.ContentSeed).IsEqual(Seed);
        AssertBool(items.All(item => item.GetParent() == rig.Anchor)).IsTrue();
        AssertThat(held.CollisionLayer).IsEqual(0u);
        // Nothing the hand held comes back a second time from the card or container list.
        AssertThat(rig.LooseCards()).IsEmpty();
        AssertThat(rig.Containers()).ContainsExactly(held);
    }

    // A booster box emptied into the hand leaves its eight booster packs there; a save brings all eight back in the
    // same order, each with the seed it had.
    [TestCase]
    public static async Task EightBoosterPacksInHandComeBackInTheirOrderWithTheirSeeds()
    {
        using var rig = new Rig("BoosterStackSaveWorld");
        var pack = rig.Placed(PackScene);
        AssertBool(rig.Hand.TryTake(pack)).IsTrue();
        AssertBool(rig.Hand.UseFront()).IsTrue();
        var before = rig.HeldSeeds();
        AssertThat(before).IsEqual(Enumerable.Range(0, CardContainerLayout.ItemsPerContainer)
            .Select(index => ContainerSeeds.ChildSeed(Seed, index)).ToArray());
        var front = rig.Hand.FrontIndex;

        await rig.SaveAndReload();

        AssertThat(rig.HeldSeeds()).IsEqual(before);
        AssertThat(rig.Hand.FrontIndex).IsEqual(front);
        AssertBool(rig.Hand.Items.All(item => ((CardContainer)item).CollisionLayer == 0)).IsTrue();
    }

    // A box opened on the floor, partly emptied and picked up comes back open in the hand, holding the same items.
    [TestCase]
    public static async Task AnOpenPartlyTakenBoxInHandComesBackOpenWithTheSameItemsLeft()
    {
        using var rig = new Rig("OpenBoxSaveWorld");
        var box = rig.Placed(BoxScene);
        box.SetLidOpen(true, instantly: true);
        for (var i = 0; i < 3; i++)
            AssertBool(box.Storage!.TakeOnto(new Transform3D(Basis.Identity, new Vector3(3f + i, 0f, 0f)))).IsTrue();
        var left = StoredItemKeys.Of(box.Storage!.Items);
        AssertBool(rig.Hand.TryTake(box)).IsTrue();

        await rig.SaveAndReload();

        var restored = (CardContainer)rig.Hand.Front!;
        AssertThat(rig.Hand.Count).IsEqual(1);
        AssertThat(restored.Kind).IsEqual(CardContainerKind.Box);
        AssertBool(restored.IsLidOpen).IsTrue();
        AssertThat(restored.Remaining).IsEqual(CardContainerLayout.ItemsPerContainer - 3);
        AssertThat(StoredItemKeys.Of(restored.Storage!.Items)).IsEqual(left);
    }

    // E4: a pile carried when the game saves is back in the hand after a reload, with the same cards in the same
    // order and the same seed, so it shows the same top card, and no copy of it lies in the world.
    [TestCase]
    public static async Task ACarriedPileComesBackInTheHandWithTheSameCardsInTheSameOrder()
    {
        using var rig = new Rig("CarriedPileSaveWorld");
        var cards = Enumerable.Range(0, 150)
            .Select(i => new StoredCard(i % 2 == 0 ? FirstSignature : null, 1000 + i, i + 1))
            .ToList();
        var pile = CardBundle.Create(CardBundleKind.Pile, cards);
        rig.Scene.World.AddChild(pile);
        var seed = pile.PileSeed;
        AssertBool(rig.Hand.TryTake(pile)).IsTrue();

        await rig.SaveAndReload();

        AssertThat(rig.Hand.Count).IsEqual(1);
        var held = (CardBundle)rig.Hand.Front!;
        AssertThat(held.Kind).IsEqual(CardBundleKind.Pile);
        AssertBool(held.IsHeld).IsTrue();
        AssertThat(held.CollisionLayer).IsEqual(0u);
        AssertThat(held.PileSeed).IsEqual(seed);
        AssertThat(held.Cards.Select(card => card.LookSeed).ToArray())
            .IsEqual(cards.Select(card => card.LookSeed).ToArray());
        AssertThat(held.Cards.Select(card => card.Price).ToArray()).IsEqual(cards.Select(card => card.Price).ToArray());
        AssertBool(held.Cards[0].Signature!.Value.Elements.SequenceEqual(FirstSignature.Elements)).IsTrue();
        AssertObject(held.Cards[1].Signature).IsNull();
        AssertThat(held.Peek()).IsEqual(cards[^1]);
        AssertThat(rig.Scene.Tree.GetNodesInGroup(CardBundle.GroupName).OfType<CardBundle>()
            .Where(bundle => !bundle.IsQueuedForDeletion()).ToArray()).ContainsExactly(held);
    }

    // The hand record is read before anything is freed, so a broken one leaves the hand and the world as they were.
    [TestCase]
    public static async Task AMalformedHandRecordLeavesTheSceneAsItWas()
    {
        using var rig = new Rig("MalformedHandWorld");
        var card = rig.LooseCard(FirstSignature);
        var booster = rig.Placed(BoosterScene);
        var floorBox = rig.Placed(BoxScene);
        AssertBool(rig.Hand.TryTake(card)).IsTrue();
        AssertBool(rig.Hand.TryTake(booster)).IsTrue();
        var save = new NodeSave();
        rig.Scene.Service!.Save(save);
        save.SetOrAddProperty("hand", new Dictionary<string, object>
        {
            ["Front"] = 5,
            ["Items"] = new List<object>(),
        });

        AssertThrown(() => rig.Scene.Service.Load(save)).IsInstanceOf<FormatException>();
        await SaveWorld.TwoFrames();

        AssertThat(rig.Hand.Items).ContainsExactly(card, booster);
        AssertThat(rig.Hand.FrontIndex).IsEqual(1);
        AssertBool(GodotObject.IsInstanceValid(floorBox) && !floorBox.IsQueuedForDeletion()).IsTrue();
    }

    // Each broken hand record fails the parse: a front that is not one of the items, an item that is not exactly one
    // card, one container or one pile, a card that cannot be read, and a carried pile without cards.
    [TestCase("front past the items")]
    [TestCase("front on an empty hand")]
    [TestCase("empty item")]
    [TestCase("card and container")]
    [TestCase("card and pile")]
    [TestCase("short signature")]
    [TestCase("pile without cards")]
    public static void AMalformedHandRecordFailsTheParse(string fault)
    {
        var card = new Dictionary<string, object> { ["Type"] = "card", ["LookSeed"] = 1 };
        var container = new Dictionary<string, object>
        {
            ["ScenePath"] = BoosterScene, ["Kind"] = "Booster", ["Position"] = Vector3.Zero,
            ["Rotation"] = Vector3.Zero,
        };
        var (front, item) = fault switch
        {
            "front past the items" => (1, new Dictionary<string, object> { ["Card"] = card }),
            "front on an empty hand" => (0, null),
            "empty item" => (0, new Dictionary<string, object>()),
            "card and container" => (0, new Dictionary<string, object> { ["Card"] = card, ["Container"] = container }),
            "card and pile" => (0, new Dictionary<string, object> { ["Card"] = card, ["Pile"] = Pile(card) }),
            "short signature" => (0, new Dictionary<string, object>
            {
                ["Card"] = new Dictionary<string, object> { ["Type"] = "card", ["Signature"] = new[] { 0.5f, 0.5f } },
            }),
            "pile without cards" => (0, new Dictionary<string, object> { ["Pile"] = Pile() }),
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Unknown fault")
        };
        var raw = new Dictionary<string, object>
        {
            ["Front"] = front,
            ["Items"] = item == null ? new List<object>() : new List<object> { item },
        };

        AssertThrown(() => SavedHand.Parse(raw)).IsInstanceOf<FormatException>();
    }

    private static Dictionary<string, object> Pile(params object[] cards) =>
        new() { ["Cards"] = cards.ToList(), ["Seed"] = 7 };

    // A hand item that reads but cannot be built, here a "container" whose scene is none, costs only itself.
    [TestCase]
    public static async Task AHandItemThatCannotBeBuiltIsLoggedAndTheRestComeBack()
    {
        using var rig = new Rig("UnbuildableHandItemWorld");
        // Disposing the rig clears the sink again.
        var sink = new RecordingLog();
        ILog.Sink = sink;

        rig.Scene.Service!.Load(SaveHoldingAnUnbuildableItemThenACard());
        await SaveWorld.TwoFrames();

        AssertThat(rig.Hand.Items.Count).IsEqual(1);
        AssertBool(rig.Hand.Items[0] is CardController).IsTrue();
        AssertBool(sink.Errors.Any(error => error.Contains("item 0 could not be built"))).IsTrue();
    }

    private static NodeSave SaveHoldingAnUnbuildableItemThenACard()
    {
        var unbuildable = new Dictionary<string, object>
        {
            ["Container"] = new Dictionary<string, object>
            {
                ["ScenePath"] = "res://Scenes/UI/CardSlot.tscn", ["Kind"] = "Booster", ["Position"] = Vector3.Zero,
                ["Rotation"] = Vector3.Zero,
            },
        };
        var card = new Dictionary<string, object>
        {
            ["Card"] = new Dictionary<string, object> { ["Type"] = "card", ["LookSeed"] = 1 },
        };
        var save = new NodeSave();
        save.SetOrAddProperty("hand", new Dictionary<string, object>
        {
            ["Front"] = 1,
            ["Items"] = new List<object> { unbuildable, card },
        });
        return save;
    }

    [TestCase]
    public static async Task ABoxOnTheFloorComesBackOnTheFloor()
    {
        using var scene = new SaveWorld("FloorSaveWorld", addCardsToTree: false);
        AddNode(scene.World, autoFree: false);
        scene.Enter();
        var position = new Vector3(2f, 0f, 3f);
        PlacedBox(scene, position);

        SavedContainers.Restore(scene.Tree, CaptureAndParse(scene), scene.World);

        // Checked before any frame runs, so physics has not moved the box off its saved position.
        var restored = OnlyRestoredBox(scene);
        AssertBool(restored.GetParent() == scene.World).IsTrue();
        AssertThat(restored.GlobalPosition).IsEqual(position);
        AssertThat(restored.ContentSeed).IsEqual(Seed);

        // Restore queue-frees the scene's own box; a frame lets Godot free it before the test ends.
        await SaveWorld.TwoFrames();
    }

    [TestCase]
    public static void AShutBoxSavedOnTheFloorReadsShut()
    {
        using var scene = new SaveWorld("ShutBoxSaveWorld", addCardsToTree: false);
        AddNode(scene.World, autoFree: false);
        scene.Enter();
        PlacedBox(scene, Vector3.Zero);

        AssertBool(CaptureAndParse(scene).Single().LidOpen).IsFalse();
    }

    // Only a cardboard box holds stored items, and each one must be readable: a card with an eight-value signature,
    // or a booster or booster box with a scene.
    [TestCase("Pack", "card")]
    [TestCase("Box", "coin")]
    [TestCase("Box", "nested box")]
    [TestCase("Box", "short signature")]
    [TestCase("Box", "container without a scene")]
    public static void AContainerRecordWithUnreadableContentsIsMalformed(string kind, string item)
    {
        var raw = new List<object>
        {
            new Dictionary<string, object>
            {
                ["ScenePath"] = BoxScene,
                ["Kind"] = kind,
                ["Position"] = new Vector3(1f, 0f, 2f),
                ["Rotation"] = Vector3.Zero,
                ["Contents"] = new List<object> { StoredItemRecord(item) },
            },
        };

        AssertThrown(() => SavedContainers.Parse(raw)).IsInstanceOf<FormatException>();
    }

    private static Dictionary<string, object> StoredItemRecord(string item) => item switch
    {
        "card" => new Dictionary<string, object> { ["Type"] = "card", ["LookSeed"] = 1 },
        "coin" => new Dictionary<string, object> { ["Type"] = "coin" },
        "nested box" => new Dictionary<string, object>
            { ["Type"] = "container", ["ScenePath"] = BoxScene, ["Kind"] = "Box" },
        "short signature" => new Dictionary<string, object>
            { ["Type"] = "card", ["Signature"] = new[] { 0.5f, 0.5f } },
        "container without a scene" => new Dictionary<string, object> { ["Type"] = "container", ["Kind"] = "Booster" },
        _ => throw new ArgumentOutOfRangeException(nameof(item), item, "Unknown test item")
    };

    private static CardContainer PlacedBox(SaveWorld scene, Vector3 position)
    {
        var box = GD.Load<PackedScene>(BoxScene).Instantiate<CardContainer>();
        box.ContentSeed = Seed;
        box.Spawning = scene.Spawner;
        scene.World.AddChild(box);
        box.GlobalPosition = position;
        return box;
    }

    private static List<SavedContainers.Saved> CaptureAndParse(SaveWorld scene) =>
        SavedContainers.Parse(SavedContainers.Capture(scene.Tree));

    private static CardContainer OnlyRestoredBox(SaveWorld scene)
    {
        var boxes = scene.Tree.GetNodesInGroup("card_containers").OfType<CardContainer>()
            .Where(container => container.SceneFilePath == BoxScene && !container.IsQueuedForDeletion())
            .ToList();
        AssertThat(boxes).HasSize(1);
        return boxes.Single();
    }

    /// <summary>
    ///     A world with a save service on an in-memory slot, a camera as the hand anchor, and the player's hand, built
    ///     and injected the way the composition root does it.
    /// </summary>
    private sealed class Rig : IDisposable
    {
        public Rig(string name)
        {
            Scene = new SaveWorld(name);
            TestServices.Container.RegisterSingleton(Substitute.For<IInputService>());
            Anchor = new Camera3D { Name = "Eye" };
            Scene.World.AddChild(Anchor);
            Hand = TestServices.Inject(new Scripts.Features.Hand.Components.Hand { Name = "Hand" });
            Scene.World.AddChild(Hand);
            Hand.SetReferences(Anchor);
            Scene.Add(new GameSaveService(new InMemorySlotFileSystem(), SaveWorld.SlotNamed("hand"))
                { AutoLoadOnStart = false });
            AddNode(Scene.World, autoFree: false);
            Scene.Enter();
        }

        public SaveWorld Scene { get; }
        public Camera3D Anchor { get; }
        public Scripts.Features.Hand.Components.Hand Hand { get; }

        public CardController LooseCard(CardSignature signature)
        {
            var card = new CardController { Signature = signature };
            Scene.World.AddChild(card);
            return card;
        }

        public CardContainer Placed(string scenePath)
        {
            var container = GD.Load<PackedScene>(scenePath).Instantiate<CardContainer>();
            container.ContentSeed = Seed;
            container.Spawning = Scene.Spawner;
            Scene.World.AddChild(container);
            return container;
        }

        // Load defers the hand and card restores and frees the old containers at the end of the frame: wait for all.
        public async Task SaveAndReload()
        {
            AssertBool(Scene.Service!.ManualSave()).IsTrue();
            Scene.Service.LoadGame();
            await SaveWorld.TwoFrames();
        }

        public List<CardController> LooseCards() =>
            Scene.World.GetChildren().OfType<CardController>().Where(card => !card.IsQueuedForDeletion()).ToList();

        public List<CardContainer> Containers() =>
            Scene.Tree.GetNodesInGroup("card_containers").OfType<CardContainer>()
                .Where(container => !container.IsQueuedForDeletion()).ToList();

        public ulong[] HeldSeeds() =>
            Hand.Items.OfType<CardContainer>().Select(container => container.ContentSeed!.Value).ToArray();

        public void Dispose() => Scene.Dispose();
    }
}
