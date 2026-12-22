using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Workshop.Components;
using CardCleaner.Tests.TestUtilities;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Workshop.Components;

/// <summary>
/// The credit card seeder seats its card from a deferred call, which can run after the seeder was freed.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CreditCardSeederTest
{
    private const string SlotScene = "res://Scenes/UI/CardSlot.tscn";

    private ICardSpawningService _spawner = null!;
    private Node3D _parent = null!;
    private DeckSlot _slot = null!;
    private CreditCardSeeder _seeder = null!;

    [BeforeTest]
    public void Setup()
    {
        _spawner = Substitute.For<ICardSpawningService>();
        _spawner.SpawnCard(Arg.Any<CardSignature>(), Arg.Any<Transform3D>(), Arg.Any<Node3D>())
            .Returns(call =>
            {
                var card = new Node3D { Name = "CreditCard" };
                call.ArgAt<Node3D>(2).AddChild(card);
                return card;
            });
        TestServices.Container.RegisterSingleton(_spawner);

        // The nodes join the tree in the hook, so gdUnit counts none of them as orphans when the hook returns.
        _parent = AddNode(new Node3D { Name = "Parent" });
        _slot = GD.Load<PackedScene>(SlotScene).Instantiate<DeckSlot>();
        _parent.AddChild(_slot);
    }

    /// <summary>A seeder for the slot; entering the tree queues its deferred seeding call.</summary>
    private CreditCardSeeder AddSeeder()
    {
        _seeder = new CreditCardSeeder { Slot = _slot, SpawnParent = _parent };
        _parent.AddChild(_seeder);
        return _seeder;
    }

    [AfterTest]
    public static void Cleanup()
    {
        TestServices.Reset();
    }

    [TestCase]
    public async Task Seed_AfterTheSeederWasFreed_ReturnsQuietly()
    {
        // Entering the tree queues the deferred seeding call; the seeder is freed before that call runs.
        AddSeeder();
        _seeder.Free();

        await ISceneRunner.SyncProcessFrame;

        _spawner.DidNotReceiveWithAnyArgs().SpawnCard(default, default, default!);
    }

    [TestCase]
    public void Seed_CalledDirectlyOnAFreedSeeder_DoesNotThrow()
    {
        AddSeeder();
        var seeder = _seeder;
        seeder.Free();

        seeder.Seed(_spawner);

        _spawner.DidNotReceiveWithAnyArgs().SpawnCard(default, default, default!);
    }

    [TestCase]
    public async Task Seed_ForASeederInTheScene_SeatsItsCardInTheSlot()
    {
        AddSeeder();

        await ISceneRunner.SyncProcessFrame;

        AssertThat(_seeder.Card).IsNotNull();
        _spawner.Received(1).SpawnCard(Arg.Any<CardSignature>(),
            Arg.Is<Transform3D>(seat => seat.Origin.IsEqualApprox(_slot.SeatPosition(0))), _parent);
    }
}
