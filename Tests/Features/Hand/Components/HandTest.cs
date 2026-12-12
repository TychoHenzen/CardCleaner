using System;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Packs.Components;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Scripts.Features.Packs.Services;
using CardCleaner.Tests.Features.Packs;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Hand.Components;

/// <summary>
///     The player's one hand on live bodies: what it takes and refuses, how a held body is put out of play and back,
///     the stack and its top item, the front (wheel, Q, X's release), the fan with the front raised at its right end
///     and every item in front of the one under it, the carried box, and the room a booster in front needs for its
///     cards.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public partial class HandTest
{
    private const string BoxScene = "res://Scenes/Shop/Items/CardboardBox.tscn";
    private const string PackScene = "res://Scenes/Shop/Items/Pack.tscn";
    private const string BoosterScene = "res://Scenes/Shop/Items/Booster.tscn";
    private const string CardScene = "res://Scenes/Components/CardShader.tscn";
    private const ulong Seed = 777;

    private Node3D _world = null!;
    private Camera3D _anchor = null!;
    private Mocking.MockCardSpawner _cardSpawner = null!;
    private RecordingCardSpawner _spawner = null!;
    private Scripts.Features.Hand.Components.Hand _hand = null!;
    private Action? _qPress;
    private Action<MouseActionArgs>? _wheelUp;
    private Action<MouseActionArgs>? _wheelDown;

    [Before]
    public static void SetupSuite()
    {
        TestServices.Reset();
    }

    [BeforeTest]
    public void Setup()
    {
        _world = Assertions.AddNode(new Node3D());
        // The hand anchor is the player's camera in the game, so a held body's parent is a Camera3D.
        _anchor = new Camera3D { Name = "HandAnchor" };
        _world.AddChild(_anchor);

        _cardSpawner = new Mocking.MockCardSpawner { Name = "MockSpawner" };
        _world.AddChild(_cardSpawner);
        TestServices.Container.RegisterSingleton<ICardSpawner>(_cardSpawner);
        _spawner = new RecordingCardSpawner();

        var input = Substitute.For<IInputService>();
        input.When(x => x.RegisterAction(Arg.Any<object>(), "hand_put_down", Key.Q, Arg.Any<Action>()))
            .Do(ci => _qPress = ci.Arg<Action>());
        input.When(x => x.RegisterAction(Arg.Any<object>(), "hand_next", MouseButton.WheelUp,
                Arg.Any<Action<MouseActionArgs>>()))
            .Do(ci => _wheelUp = ci.Arg<Action<MouseActionArgs>>());
        input.When(x => x.RegisterAction(Arg.Any<object>(), "hand_previous", MouseButton.WheelDown,
                Arg.Any<Action<MouseActionArgs>>()))
            .Do(ci => _wheelDown = ci.Arg<Action<MouseActionArgs>>());
        TestServices.Container.RegisterSingleton(input);

        _hand = TestServices.Inject(new Scripts.Features.Hand.Components.Hand());
        _world.AddChild(_hand);
        _hand.SetReferences(_anchor);
    }

    [AfterTest]
    public static void Cleanup()
    {
        TestServices.Reset();
    }

    [TestCase]
    public void AnEmptyHandHasNoFrontAndAllItsRoom()
    {
        AssertThat(_hand.Count).IsEqual(0);
        AssertThat(_hand.FrontIndex).IsEqual(-1);
        AssertThat(_hand.Front).IsNull();
        AssertThat(_hand.Room).IsEqual(IHand.MostPlaces);
    }

    [TestCase]
    public void ATakenCardIsFrozenOffEveryLayerWithItsShapeOffUnderTheAnchor()
    {
        var card = MakeCard("Card");

        AssertBool(_hand.TryTake(card)).IsTrue();

        AssertBool(card.Freeze).IsTrue();
        AssertThat(card.CollisionLayer).IsEqual(0u);
        AssertBool(card.GetNode<CollisionShape3D>("CardCollision").Disabled).IsTrue();
        AssertBool(card.GetParent() == _anchor).IsTrue();
        AssertThat(_hand.Cards.ToArray()).IsEqual(new RigidBody3D[] { card });
    }

    [TestCase]
    public void ATakenContainerIsFrozenOnNoLayerOrMaskUnderTheAnchor()
    {
        var booster = Make(BoosterScene);
        booster.CollisionLayer = 4;
        booster.CollisionMask = 6;

        AssertBool(_hand.TryTake(booster)).IsTrue();

        AssertBool(booster.IsHeld).IsTrue();
        AssertBool(booster.Freeze).IsTrue();
        AssertThat(booster.CollisionLayer).IsEqual(0u);
        AssertThat(booster.CollisionMask).IsEqual(0u);
    }

    [TestCase]
    public void TheSameBodyIsNotTakenTwice()
    {
        var card = MakeCard("Card");
        _hand.TryTake(card);

        AssertBool(_hand.TryTake(card)).IsFalse();

        AssertThat(_hand.Count).IsEqual(1);
    }

    [TestCase]
    public void AFreedBodyOrABodyThatIsNeitherCardNorContainerIsNotTaken()
    {
        var gone = MakeCard("Gone");
        gone.Free();
        var other = new RigidBody3D();
        _world.AddChild(other);

        AssertBool(_hand.TryTake(gone)).IsFalse();
        AssertBool(_hand.TryTake(other)).IsFalse();
        AssertThat(_hand.Count).IsEqual(0);
    }

    // E1: cards and booster packs share one stack in the order they were taken, and the last one taken is the front,
    // raised at the right end of the fan and drawn over every other item.
    [TestCase]
    public void TheLastItemTakenIsTheFrontOnTopAtTheRightEndOfTheFan()
    {
        var first = MakeCard("A");
        var booster = Make(BoosterScene);
        var last = MakeCard("C");

        _hand.TryTake(first);
        _hand.TryTake(booster);
        _hand.TryTake(last);

        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { first, booster, last });
        AssertThat(_hand.Cards.ToArray()).IsEqual(new RigidBody3D[] { first, last });
        AssertThat(_hand.Front).IsSame(last);
        AssertTopRaisedAtTheRightEndOverTheRest();
    }

    [TestCase]
    public void ABoxOrBoosterBoxIsTakenOnlyIntoAnEmptyHandAndThenTakesNothingElse()
    {
        var card = MakeCard("Card");
        var box = Make(BoxScene);
        _hand.TryTake(card);

        AssertBool(_hand.TryTake(box)).IsFalse();
        AssertBool(_hand.TryTake(Make(PackScene))).IsFalse();

        _hand.PutFrontDown();
        AssertBool(_hand.TryTake(box)).IsTrue();
        AssertBool(_hand.TryTake(card)).IsFalse();
        AssertBool(_hand.TryTake(Make(BoosterScene))).IsFalse();
        AssertThat(_hand.Room).IsEqual(0);
        AssertThat(_hand.Front).IsSame(box);
    }

    [TestCase]
    public void TheHandHoldsAtMostItsPlacesAndRefusesOneMore()
    {
        var cards = Enumerable.Range(0, IHand.MostPlaces).Select(i => MakeCard($"Card{i}")).ToList();
        foreach (var card in cards)
            AssertBool(_hand.TryTake(card)).IsTrue();

        AssertThat(_hand.Room).IsEqual(0);
        AssertBool(_hand.TryTake(Make(BoosterScene))).IsFalse();
        AssertThat(_hand.Count).IsEqual(IHand.MostPlaces);
    }

    // E2: one wheel step up, on the press only, turns the stack: B comes to the top at the right end and C, the old
    // top, goes to the bottom at the left end. A step down turns it back, and Q sets the top card, B, down.
    [TestCase]
    public void OneWheelStepUpBringsTheNextCardToTheTopAndSendsTheOldTopToTheBottom()
    {
        var a = MakeCard("A");
        var b = MakeCard("B");
        var c = MakeCard("C");
        foreach (var card in new[] { a, b, c })
            _hand.TryTake(card);

        _wheelUp!.Invoke(new MouseActionArgs(true, false));
        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { c, a, b });
        _wheelUp!.Invoke(new MouseActionArgs(false, false));
        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { c, a, b });
        AssertThat(_hand.Front).IsSame(b);
        AssertTopRaisedAtTheRightEndOverTheRest();

        _wheelDown!.Invoke(new MouseActionArgs(true, false));
        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { a, b, c });
        _wheelUp!.Invoke(new MouseActionArgs(true, false));
        _qPress!.Invoke();

        AssertBool(b.GetParent() == _cardSpawner).IsTrue();
        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { c, a });
        AssertThat(_hand.Front).IsSame(a);
    }

    // E3: a fourth card taken onto A, B and C lands on top as the front, C just under it, and Q sets it down.
    [TestCase]
    public void ANewlyTakenCardLandsOnTopAsTheFrontAndQSetsItDown()
    {
        var held = new[] { MakeCard("A"), MakeCard("B"), MakeCard("C") };
        foreach (var card in held)
            _hand.TryTake(card);
        var d = MakeCard("D");

        AssertBool(_hand.TryTake(d)).IsTrue();

        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { held[0], held[1], held[2], d });
        AssertThat(_hand.Front).IsSame(d);
        AssertTopRaisedAtTheRightEndOverTheRest();

        _qPress!.Invoke();

        AssertBool(d.GetParent() == _cardSpawner).IsTrue();
        AssertThat(_hand.Front).IsSame(held[2]);
    }

    // E4: a booster pack 45 mm thick and then two cards: each item lies wholly in front of the one under it, so no
    // card pokes through the booster pack. Turned once, the booster pack lies over a card, and that holds too.
    [TestCase]
    public void ABoosterPackAndTwoCardsEachLieWhollyInFrontOfTheItemUnderIt()
    {
        var booster = Make(BoosterScene);
        _hand.TryTake(booster);
        _hand.TryTake(MakeCard("A"));
        _hand.TryTake(MakeCard("B"));

        AssertEachItemClearsTheOneUnderIt();

        _hand.Rotate(1);

        AssertThat(_hand.Items[1]).IsSame(booster);
        AssertEachItemClearsTheOneUnderIt();
    }

    // E5: no two of ten held cards meet at one depth, the raised front included, so no face flickers through another,
    // and a turn of the stack keeps it so.
    [TestCase]
    public void TenHeldCardsEachLieWhollyInFrontOfTheCardUnderIt()
    {
        for (var i = 0; i < 10; i++)
            _hand.TryTake(MakeCard($"Card{i}"));

        AssertEachItemClearsTheOneUnderIt();
        AssertTopRaisedAtTheRightEndOverTheRest();

        _wheelUp!.Invoke(new MouseActionArgs(true, false));

        AssertEachItemClearsTheOneUnderIt();
        AssertTopRaisedAtTheRightEndOverTheRest();
    }

    // A full hand of booster packs, each 46 mm deep with its text, keeps its front where a single item lies, in view
    // and far past the camera's near plane, and the packs under it recede instead of coming at the camera.
    [TestCase]
    public void AFullHandOfBoosterPacksKeepsItsFrontInViewAtTheFansDepth()
    {
        while (_hand.Room > 0)
            _hand.TryTake(Make(BoosterScene));

        var front = _hand.Front!;
        AssertThat(_hand.Count).IsEqual(IHand.MostPlaces);
        AssertThat(front.Position.Z).IsBetween(_hand.FanCenter.Z - 1e-4f, _hand.FanCenter.Z + 1e-4f);
        AssertThat(-DepthSpan(front).Face).IsGreater(_anchor.Near);
        AssertBool(_anchor.IsPositionInFrustum(front.GlobalPosition)).IsTrue();
        AssertEachItemClearsTheOneUnderIt();
    }

    [TestCase]
    public void SetFrontMakesThatItemTheFrontAndRefusesAMissingOne()
    {
        var items = new Node3D[] { MakeCard("A"), MakeCard("B"), MakeCard("C") };
        foreach (var item in items)
            _hand.TryTake(item);

        AssertBool(_hand.SetFront(2)).IsTrue();
        AssertThat(_hand.Front).IsSame(items[2]);
        AssertBool(_hand.SetFront(3)).IsFalse();
        AssertThat(_hand.Front).IsSame(items[2]);
    }

    [TestCase]
    public void ABoxIsCarriedLevelAtTheBoxOffset()
    {
        var box = Make(BoxScene);

        _hand.TryTake(box);

        AssertThat(box.Position).IsEqual(_hand.BoxHoldOffset);
        AssertBool(box.Basis.IsEqualApprox(Basis.Identity)).IsTrue();
    }

    [TestCase]
    public void QSetsTheFrontItemDownInFrontWithItsOwnCollisionAndTheItemUnderItBecomesTheFront()
    {
        var under = Make(BoosterScene);
        var top = Make(BoosterScene);
        top.CollisionLayer = 4;
        top.CollisionMask = 6;
        _hand.TryTake(under);
        _hand.TryTake(top);

        _qPress!.Invoke();

        AssertBool(top.GetParent() == _cardSpawner).IsTrue();
        AssertThat(top.GlobalPosition).IsEqual(new Vector3(0f, 0f, -_hand.PutDownDistance));
        AssertThat(top.CollisionLayer).IsEqual(4u);
        AssertThat(top.CollisionMask).IsEqual(6u);
        AssertBool(top.Freeze).IsFalse();
        AssertThat(_hand.Front).IsSame(under);
        AssertBool(under.GetParent() == _anchor).IsTrue();
    }

    [TestCase]
    public void QSetsAFrontCardDownWithItsShapeAndLayerBack()
    {
        var card = MakeCard("Card");
        _hand.TryTake(card);

        _qPress!.Invoke();

        AssertBool(card.GetParent() == _cardSpawner).IsTrue();
        AssertThat(card.CollisionLayer).IsEqual(_hand.CardCollisionLayer);
        AssertBool(card.GetNode<CollisionShape3D>("CardCollision").Disabled).IsFalse();
        AssertThat(_hand.Count).IsEqual(0);
    }

    [TestCase]
    public async Task ReleaseCardLetsTheCardFallAndTheRestStayFanned()
    {
        var cards = new[] { MakeCard("A"), MakeCard("B"), MakeCard("C") };
        foreach (var card in cards)
            _hand.TryTake(card);

        AssertBool(_hand.ReleaseCard(cards[0])).IsTrue();

        AssertBool(cards[0].GetParent() == _cardSpawner).IsTrue();
        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { cards[1], cards[2] });
        AssertThat(_hand.Front).IsSame(cards[2]);
        AssertBool(cards[2].Transform.IsEqualApprox(_hand.FanPoses(_hand.Items)[1])).IsTrue();
        await _world.ToSignal(_world.GetTree(), SceneTree.SignalName.ProcessFrame);
        AssertBool(cards[0].Freeze).IsFalse();
        AssertThat(cards[0].CollisionLayer).IsEqual(_hand.CardCollisionLayer);
    }

    [TestCase]
    public void ReleaseCardRefusesAContainerAndABodyTheHandDoesNotHold()
    {
        var booster = Make(BoosterScene);
        _hand.TryTake(booster);

        AssertBool(_hand.ReleaseCard(booster)).IsFalse();
        AssertBool(_hand.ReleaseCard(MakeCard("Loose"))).IsFalse();
        AssertThat(_hand.Count).IsEqual(1);
    }

    // A drop aimed with the right button lays the cards flat in front of the anchor; booster packs stay where they are.
    [TestCase]
    public void TheDropLayoutLaysOnlyTheCardsInFrontOfTheAnchor()
    {
        _anchor.GlobalPosition = new Vector3(0f, 5f, 0f);
        var card = MakeCard("Card");
        var booster = Make(BoosterScene);
        _hand.TryTake(card);
        _hand.TryTake(booster);
        var boosterPose = booster.Transform;

        _hand.PositionCardsForDrop();

        AssertThat(card.GlobalPosition.Y).IsEqualApprox(5f, 1e-4f);
        AssertThat(card.GlobalPosition.Z).IsEqualApprox(-_hand.HoldDistance, 1e-4f);
        AssertBool(booster.Transform.IsEqualApprox(boosterPose)).IsTrue();
    }

    [TestCase]
    public void HandOverMovesTheBodyIntoTheWorldWhereItHangsWithItsCollisionBack()
    {
        var booster = Make(BoosterScene);
        booster.CollisionLayer = 4;
        _hand.TryTake(booster);
        var hung = booster.GlobalPosition;

        AssertBool(_hand.HandOver(booster)).IsTrue();

        // Out of the camera before its collision is back, so it never re-enters the space inside the player.
        AssertBool(booster.GetParent() == _cardSpawner.GetNode()).IsTrue();
        AssertBool(booster.GlobalPosition.IsEqualApprox(hung)).IsTrue();
        AssertBool(booster.Freeze).IsTrue();
        AssertThat(booster.CollisionLayer).IsEqual(4u);
        AssertThat(_hand.Count).IsEqual(0);
    }

    [TestCase]
    public void AHeldBodyFreedFromTheMiddleLeavesTheHandAndTheRestCloseUp()
    {
        var items = new Node3D[] { MakeCard("A"), MakeCard("B"), MakeCard("C") };
        foreach (var item in items)
            _hand.TryTake(item);
        _hand.SetFront(2);

        items[1].Free();

        AssertThat(_hand.Count).IsEqual(2);
        AssertThat(_hand.Front).IsSame(items[2]);
        AssertBool(items[2].Transform.IsEqualApprox(_hand.FanPoses(_hand.Items)[1])).IsTrue();
    }

    [TestCase]
    public async Task DiscardFrontFreesTheFrontItem()
    {
        var box = Make(BoxScene);
        _hand.TryTake(box);

        AssertBool(_hand.DiscardFront()).IsTrue();

        AssertThat(_hand.Count).IsEqual(0);
        AssertBool(box.IsQueuedForDeletion()).IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public void UseFrontSwingsAHeldBoxOpenAndShut()
    {
        var box = Make(BoxScene);
        _hand.TryTake(box);

        AssertBool(_hand.UseFront()).IsTrue();
        AssertBool(box.IsLidOpen).IsTrue();
        AssertBool(_hand.UseFront()).IsTrue();
        AssertBool(box.IsLidOpen).IsFalse();
        AssertThat(_hand.Front).IsSame(box);
    }

    [TestCase]
    public void UseFrontOnACardDoesNothing()
    {
        _hand.TryTake(MakeCard("Card"));

        AssertBool(_hand.UseFront()).IsFalse();
    }

    // A booster box opened in the hand empties into it as its eight booster packs, the n-th with child seed n.
    [TestCase]
    public async Task UseFrontEmptiesABoosterBoxIntoTheHandAsItsEightBoosterPacks()
    {
        var pack = Make(PackScene);
        pack.ContentSeed = Seed;
        _hand.TryTake(pack);

        AssertBool(_hand.UseFront()).IsTrue();

        var held = _hand.Items.OfType<CardContainer>().ToList();
        AssertThat(held.Select(booster => booster.ContentSeed!.Value).ToArray()).IsEqual(Enumerable
            .Range(0, CardContainerLayout.ItemsPerContainer).Select(i => ContainerSeeds.ChildSeed(Seed, i)).ToArray());
        AssertBool(held.All(booster => booster is { Kind: CardContainerKind.Booster, Freeze: true, CollisionLayer: 0 }))
            .IsTrue();
        AssertBool(pack.IsInsideTree()).IsFalse();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public void ABoosterInFrontFitsOnlyWhileTheHandHasRoomForItsCardsOnceItLeaves()
    {
        var booster = Make(BoosterScene);
        var fits = IHand.MostPlaces - CardContainerLayout.ItemsPerContainer;
        for (var i = 0; i < fits; i++)
            _hand.TryTake(MakeCard($"Card{i}"));
        _hand.TryTake(booster);
        AssertBool(_hand.FrontBoosterFits).IsTrue();

        _hand.TryTake(MakeCard("OneTooMany"));
        _hand.SetFront(_hand.Items.ToList().IndexOf(booster));
        AssertThat(_hand.Front).IsSame(booster);

        AssertBool(_hand.FrontBoosterFits).IsFalse();
        AssertBool(_hand.UseFront()).IsFalse();
        AssertBool(booster.IsOpened).IsFalse();
        AssertThat(_spawner.Spawned.Count).IsEqual(0);
    }

    [TestCase]
    public async Task TheHandJoinsTheHandsGroupWhileInTheTree()
    {
        var tree = _world.GetTree();
        AssertBool(_hand.IsInGroup(IHand.GroupName)).IsTrue();

        _hand.QueueFree();
        await _world.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        AssertThat(tree.GetNodesInGroup(IHand.GroupName).Count).IsEqual(0);
    }

    [TestCase]
    public void PeekNamesTheFrontItemWithoutDrawingItsSeed()
    {
        var booster = Make(BoosterScene);
        booster.ShopPrice = 9;
        _hand.TryTake(booster);

        AssertThat(_hand.Peek()).IsEqual(new StoredContainer(BoosterScene, CardContainerKind.Booster, null, 9));
        AssertThat(booster.ContentSeed).IsNull();
    }

    [TestCase]
    public async Task TakeLastGivesTheFrontAsItsRecordAndFreesItsBody()
    {
        var card = MakeCard("Card");
        var booster = Make(BoosterScene);
        booster.ContentSeed = 31;
        booster.ShopPrice = 4;
        _hand.TryTake(card);
        _hand.TryTake(booster);
        _hand.SetFront(1);

        var taken = _hand.TakeLast();

        AssertThat(taken).IsEqual(new StoredContainer(BoosterScene, CardContainerKind.Booster, 31, 4));
        AssertBool(booster.IsQueuedForDeletion()).IsTrue();
        AssertThat(booster.GetParent()).IsNull();
        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { card });
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public void PutBuildsAContainerFromItsRecordAndTakesItIn()
    {
        AssertBool(_hand.Put(new StoredContainer(BoosterScene, CardContainerKind.Booster, 42, 9))).IsTrue();

        var booster = _hand.Front as CardContainer;
        AssertThat(booster).IsNotNull();
        AssertThat(booster!.ContentSeed).IsEqual(42ul);
        AssertThat(booster.ShopPrice).IsEqual(9);
        AssertBool(booster.GetParent() == _anchor).IsTrue();
        AssertBool(booster.Freeze).IsTrue();
        AssertThat(booster.CollisionLayer).IsEqual(0u);
    }

    [TestCase]
    public void PutBuildsACardFromItsRecordAndTakesItIn()
    {
        TestServices.Container.RegisterSingleton<ICardSpawningService>(new RecordingCardSpawner(buildBodies: true));

        AssertBool(_hand.Put(new StoredCard(null, 3, 12))).IsTrue();

        var card = _hand.Front as CardController;
        AssertThat(card).IsNotNull();
        AssertThat(card!.ShopPrice).IsEqual(12);
        AssertBool(card.HasSignature).IsFalse();
        AssertBool(card.GetParent() == _anchor).IsTrue();
        AssertThat(card.CollisionLayer).IsEqual(0u);
    }

    [TestCase]
    public void ABoosterBoxRecordGoesOnlyIntoAnEmptyHand()
    {
        var boosterBox = new StoredContainer(PackScene, CardContainerKind.Pack, 5, null);
        AssertBool(_hand.CanPut(boosterBox)).IsTrue();

        _hand.TryTake(MakeCard("Card"));

        AssertBool(_hand.CanPut(boosterBox)).IsFalse();
        AssertBool(_hand.Put(boosterBox)).IsFalse();
        AssertThat(_hand.Count).IsEqual(1);
    }

    [TestCase]
    public void WhileACardboardBoxIsHeldTheHandPeeksItsRecordAndTakesNoOtherPut()
    {
        var box = Make(BoxScene);
        _hand.TryTake(box);

        AssertThat(_hand.Peek()).IsEqual(new StoredBox(BoxScene, null, null, false));
        AssertBool(_hand.CanPut(new StoredCard(null, 1, null))).IsFalse();
        AssertBool(_hand.CanPut(new StoredBox(BoxScene, null, null, false))).IsFalse();
        AssertBool(_hand.Front == box).IsTrue();
    }

    [TestCase]
    public async Task ACardboardBoxLeavesTheHandAsItsRecordAndComesBackWithItsContentsSeedAndFlaps()
    {
        var box = Make(BoxScene);
        var held = new StoredCard(null, 3, null);
        box.Storage!.Restore(new StoredItem[] { held });
        box.ContentSeed = 11UL;
        box.SetLidOpen(true, instantly: true);
        _hand.TryTake(box);

        // Contents is a list, which a record compares by reference, so its fields are checked one by one.
        var peeked = (StoredBox)_hand.Peek()!;
        AssertThat(peeked.ScenePath).IsEqual(BoxScene);
        AssertThat(peeked.Seed).IsEqual(11UL);
        AssertBool(peeked.LidOpen).IsTrue();
        AssertThat(peeked.Contents!.ToArray()).ContainsExactly(held);
        var taken = (StoredBox)_hand.TakeLast()!;
        AssertThat(taken.Contents!.ToArray()).ContainsExactly(held);
        AssertThat(_hand.Count).IsEqual(0);

        AssertBool(_hand.Put(taken)).IsTrue();

        var again = (CardContainer)_hand.Front!;
        AssertThat(again.ContentSeed).IsEqual(11UL);
        AssertBool(again.IsLidOpen).IsTrue();
        AssertThat(again.Storage!.Items.ToArray()).ContainsExactly(held);
        AssertBool(again == box).IsFalse();
        await BoundedWait.ForQueuedFrees();
    }

    // The fan runs left to right up the stack with every face to the camera. Only the top item, the front, stands
    // out of it along its own lean, at the right end, and its back lies in front of every other item's face.
    private void AssertTopRaisedAtTheRightEndOverTheRest()
    {
        var items = _hand.Items;
        var fan = new CardFan(_hand.FanCenter, _hand.FanRadius, _hand.FanSpreadDegrees, _hand.FanFillCount, 0f);
        var topBack = DepthSpan(items[^1]).Back;
        for (var i = 0; i < items.Count - 1; i++)
        {
            var inFan = fan.Pose(i, items.Count, items[i].Position.Z - _hand.FanCenter.Z);
            AssertBool(items[i].Transform.IsEqualApprox(inFan)).OverrideFailureMessage($"item {i} stands out").IsTrue();
            AssertThat(items[i].Position.X).IsLess(items[i + 1].Position.X);
            AssertThat(DepthSpan(items[i]).Face).IsLess(topBack);
        }

        var top = fan.Pose(items.Count - 1, items.Count, items[^1].Position.Z - _hand.FanCenter.Z);
        AssertThat(items[^1].Position.DistanceTo(top.Origin))
            .IsBetween(_hand.FrontRaise * 0.99f, _hand.FrontRaise * 1.01f);
    }

    private void AssertEachItemClearsTheOneUnderIt()
    {
        var items = _hand.Items;
        for (var i = 1; i < items.Count; i++)
        {
            var clear = DepthSpan(items[i]).Back - DepthSpan(items[i - 1]).Face;
            AssertBool(clear >= _hand.FanGap * 0.99f)
                .OverrideFailureMessage($"item {i}'s back lies {clear} m in front of the face of the item under it")
                .IsTrue();
        }
    }

    // How far back and how far forward what a held item draws (every shown mesh and label, a card's text included)
    // reaches along the hand anchor's view axis (+Z points at the camera), from the corners of their bounds.
    private DepthRange DepthSpan(Node3D item)
    {
        var back = float.MaxValue;
        var face = float.MinValue;
        var fromAnchor = _anchor.GlobalTransform.AffineInverse();
        var parts = item.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>();
        foreach (var part in parts)
        {
            if (!part.IsVisibleInTree())
                continue;

            var toAnchor = fromAnchor * part.GlobalTransform;
            var bounds = part.GetAabb();
            for (var corner = 0; corner < 8; corner++)
            {
                var z = (toAnchor * bounds.GetEndpoint(corner)).Z;
                back = Mathf.Min(back, z);
                face = Mathf.Max(face, z);
            }
        }

        AssertThat(back).OverrideFailureMessage($"{item.Name} draws nothing").IsLessEqual(face);
        return new DepthRange(back, face);
    }

    // The nearest the camera a held item's back comes and its face reaches, along the hand anchor's view axis.
    private readonly record struct DepthRange(float Back, float Face);

    // The game's own card, 5 mm thick with its text drawn 3.5 mm out of its face, so a depth check sees what the
    // player sees.
    private CardController MakeCard(string name)
    {
        var card = GD.Load<PackedScene>(CardScene).Instantiate<CardController>();
        card.Name = name;
        _world.AddChild(card);
        return card;
    }

    private CardContainer Make(string scenePath)
    {
        var container = GD.Load<PackedScene>(scenePath).Instantiate<CardContainer>();
        container.Generator = new CardPackGenerator(RandomSources.Create(Seed));
        container.Spawning = _spawner;
        _world.AddChild(container);
        return container;
    }
}
