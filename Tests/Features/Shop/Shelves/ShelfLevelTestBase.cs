using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Shop.Shelves;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Shelves;

// Shared setup for the suites that put stock on a shelf level in a bare world: a world node to hang shelves on, the
// card spawner a level builds its stock through, and the helpers that place a shelf and make a card record.
[RequireGodotRuntime]
public abstract class ShelfLevelTestBase
{
    protected const string CardShelfScene = "res://Scenes/Shop/Items/Shelf.tscn";

    protected Node3D _world = null!;

    [BeforeTest]
    public async Task Setup()
    {
        TestServices.Reset();
        // A level builds what it takes through the registered card spawner, as the shop registers its own.
        TestServices.Container.RegisterSingleton<ICardSpawningService>(new ShopTestCardSpawner());
        _world = AddNode(new Node3D());
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public static async Task Teardown()
    {
        await BoundedWait.ForQueuedFrees();
        TestServices.Reset();
    }

    // Away from the origin, where loose bodies appear, so no trigger catches one on its own.
    protected CardShelf Shelf(string scene, Vector3? at = null)
    {
        var shelf = GD.Load<PackedScene>(scene).Instantiate<CardShelf>();
        shelf.Position = at ?? new Vector3(0f, 0f, -5f);
        _world.AddChild(shelf);
        return shelf;
    }

    protected static StoredCard Card(float febris, int? price = null) =>
        new(new CardSignature([0f, febris, 0f, 0f, 0f, 0f, 0f, 0f]), 7, price);
}
