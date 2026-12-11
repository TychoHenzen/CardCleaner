using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Card.Services;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Portal.Components;
using CardCleaner.Scripts.Features.SaveSlots.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.SaveSlots.Services.SaveGame;
using CardCleaner.Tests.Features.Shop;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Shared harness for the shop scene seam suites: instantiates the shop scene, hands the scene-owned
/// services to the test service container, and moves the player and holds cards so each suite only states its
/// scenario.
/// </summary>
public sealed class ShopSeamRig
{
    public const int SettleFrames = 4;

    public static readonly Vector3 BackofficeMiddle = new(12f, 0.95f, -3f);
    public static readonly Vector3 NearTheSeam = new(12f, 0.95f, -5.5f);
    public static readonly Vector3 InTheDoorway = new(12.2f, 0.95f, -7.4f);

    // Workshop-local spots: in front of the way back's doorway, and inside its crossing depth.
    private static readonly Vector3 NearTheReturn = new(-3.8f, 0.95f, 3.0f);
    private static readonly Vector3 InTheReturnDoorway = new(-3.6f, 0.95f, 5.4f);

    private ShopSeamRig(Node3D shop)
    {
        Shop = shop;
        Player = shop.GetNode<PlayerController>("Player");
        Seam = shop.GetNode<WallSeam>("World/Markers/SeamLocation/Seam");
        ReturnSeam = shop.GetNode<WallSeam>("World/Workshop/ReturnSeam");
        WorkshopEntry = shop.GetNode<Node3D>("World/Workshop/WorkshopEntry");
        Hand = Player.GetNode<IHand>("CardInteraction/Hand");
    }

    public Node3D Shop { get; }
    public PlayerController Player { get; }
    public WallSeam Seam { get; }
    public WallSeam ReturnSeam { get; }
    public Node3D WorkshopEntry { get; }
    public IHand Hand { get; }

    public static async Task<ShopSeamRig> Create()
    {
        var rig = new ShopSeamRig(GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>());

        // The test scene is not the current scene, so hand the scene-owned services over directly.
        TestServices.Reset();
        TestServices.Container.RegisterSingleton<IGameSettings>(
            rig.Shop.GetNode<GameSettings>("Services/GameSettings"));
        TestServices.Container.RegisterSingleton<ICardSpawner>(rig.Shop.GetNode<Node3D>("World/Cards") as ICardSpawner
            ?? throw new System.InvalidOperationException("World/Cards must be the card spawner"));

        AddNode(rig.Shop);
        await Settle();
        return rig;
    }

    /// <summary>
    /// The shop as the game opens it on a save slot: the current scene, with its save service reading and writing
    /// <paramref name="slot" /> in <paramref name="files" />, so it loads that slot as it starts. The caller frees
    /// <see cref="Shop" /> and puts the previous current scene back.
    /// </summary>
    public static async Task<ShopSeamRig> OpenOnSlot(ISlotFileSystem files, SaveSlotName slot)
    {
        // The rig resets the container, so the save and card services are registered after it and before the shop
        // enters the tree; the shop's GameSaveService resolves them in its _Ready.
        var shop = ShopOrderingRig.LoadShopWithServices();
        var slots = new ActiveSaveSlot();
        slots.Activate(slot);
        var container = TestServices.Container;
        container.RegisterSingleton<IActiveSaveSlot>(slots);
        container.RegisterSingleton<ISlotFileSystem>(files);
        container.RegisterSingleton<SlotStore>(new SlotStore(files));
        container.RegisterSingleton<ISaveGameCommand>(shop.GetNode<GameSaveService>("Services/GameSaveService"));

        // A saved card is respawned on load, which needs the generator, the random sources and the card providers.
        TestServices.RegisterGameServiceClasses(container);
        container.RegisterSingleton(new RandomNumberGenerator { Seed = 1 });
        container.RegisterSingleton(RandomSources.Create(1u));
        shop.GetNode<CardServiceProvider>("Services/CardServiceProvider").RegisterServices(container);
        shop.GetNode<CardSpawningService>("Services/SpawningService").RegisterServices(container);

        AddNode(shop, autoFree: false);
        ((SceneTree)Engine.GetMainLoop()).CurrentScene = shop;
        await Settle();
        return new ShopSeamRig(shop);
    }

    public static CardSignature Special() => new CardSignature().With(Element.Febris, 0.3f);

    public async Task<CardController> Hold(CardSignature signature)
    {
        var card = ShopTestCards.Create(signature);
        Shop.GetNode("World/Cards").AddChild(card);
        Hand.TryTake(card);
        await Settle();
        return card;
    }

    public async Task Drop(CardController card)
    {
        Hand.ReleaseCard(card);
        await Settle();
    }

    public async Task MovePlayer(Vector3 position)
    {
        Player.GlobalPosition = position;
        Player.Velocity = Vector3.Zero;
        await Settle();
    }

    /// <summary>
    /// Walks up to the workshop's way back and steps into it, which moves the player into the backoffice.
    /// </summary>
    public async Task WalkBackThroughTheReturn()
    {
        var workshop = Shop.GetNode<Node3D>("World/Workshop").GlobalPosition;
        await MovePlayer(workshop + NearTheReturn);
        await MovePlayer(workshop + InTheReturnDoorway);
    }

    public static Task Settle() => BoundedWait.SyncPhysicsFrames(SettleFrames);
}
