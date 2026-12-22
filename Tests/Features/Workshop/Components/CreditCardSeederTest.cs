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
            .Returns(_ => new Node3D { Name = "CreditCard" });
        TestServices.Container.RegisterSingleton(_spawner);

        _parent = new Node3D { Name = "Parent" };
        _slot = GD.Load<PackedScene>(SlotScene).Instantiate<DeckSlot>();
        _seeder = new CreditCardSeeder { Slot = _slot, SpawnParent = _parent };
        _parent.AddChild(_slot);
        _parent.AddChild(_seeder);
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
        AddNode(_parent);
        _seeder.Free();

        await ISceneRunner.SyncProcessFrame;

        _spawner.DidNotReceiveWithAnyArgs().SpawnCard(default, default, default!);
    }

    [TestCase]
    public void Seed_CalledDirectlyOnAFreedSeeder_DoesNotThrow()
    {
        AddNode(_parent);
        var seeder = _seeder;
        seeder.Free();

        seeder.Seed(_spawner);

        _spawner.DidNotReceiveWithAnyArgs().SpawnCard(default, default, default!);
    }

    [TestCase]
    public async Task Seed_ForASeederInTheScene_SeatsItsCardInTheSlot()
    {
        AddNode(_parent);

        await ISceneRunner.SyncProcessFrame;

        AssertThat(_seeder.Card).IsNotNull();
        _spawner.Received(1).SpawnCard(Arg.Any<CardSignature>(),
            Arg.Is<Transform3D>(seat => seat.Origin.IsEqualApprox(_slot.SeatPosition(0))), _parent);
    }
}
