using System;
using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.CardStacks.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using CardCleaner.Scripts.Features.Packs.Models;
using CardCleaner.Tests.TestUtilities;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Hand.Components;

/// <summary>
///     A pile in the player's hand: carried whole as the hand's only item, level and low in the view whatever its size,
///     with every card and its look, and set down whole and level by Q with its own layers back. A deck is never
///     carried whole.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandPileTest
{
    private const int PileCount = 150;

    // The near rim of a set-down pile stays at least this far from the eye's line down: past the player's capsule.
    private const float CapsuleRadius = 0.5f;

    private Node3D _world = null!;
    private Camera3D _anchor = null!;
    private Mocking.MockCardSpawner _cardSpawner = null!;
    private Scripts.Features.Hand.Components.Hand _hand = null!;
    private Action? _qPress;

    [BeforeTest]
    public void Setup()
    {
        TestServices.Reset();
        _world = AddNode(new Node3D());
        // The hand anchor is the player's camera in the game, so a carried pile's parent is a Camera3D.
        _anchor = new Camera3D { Name = "HandAnchor" };
        _world.AddChild(_anchor);

        _cardSpawner = new Mocking.MockCardSpawner { Name = "MockSpawner" };
        _world.AddChild(_cardSpawner);
        TestServices.Container.RegisterSingleton<ICardSpawner>(_cardSpawner);

        var input = Substitute.For<IInputService>();
        input.When(x => x.RegisterAction(Arg.Any<object>(), "hand_put_down", Key.Q, Arg.Any<Action>()))
            .Do(ci => _qPress = ci.Arg<Action>());
        TestServices.Container.RegisterSingleton(input);

        _hand = TestServices.Inject(new Scripts.Features.Hand.Components.Hand());
        _world.AddChild(_hand);
        _hand.SetReferences(_anchor);
    }

    [AfterTest]
    public static void Cleanup() => TestServices.Reset();

    [TestCase]
    public void APileIsTakenOnlyIntoAnEmptyHandAndThenTakesNothingElse()
    {
        var pile = MakePile(PileCount);
        var card = MakeCard();
        AssertBool(_hand.TryTake(card)).IsTrue();

        AssertBool(_hand.TryTake(pile)).IsFalse();
        AssertBool(pile.IsHeld).IsFalse();

        _qPress!.Invoke();
        AssertBool(_hand.TryTake(pile)).IsTrue();

        AssertThat(_hand.Items.ToArray()).IsEqual(new Node3D[] { pile });
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertBool(pile.IsHeld).IsTrue();
        AssertBool(pile.Freeze).IsTrue();
        AssertThat(pile.CollisionLayer).IsEqual(0u);
        AssertThat(pile.CollisionMask).IsEqual(0u);
        AssertBool(_hand.CanTake(card)).IsFalse();
        AssertThat(_hand.Room).IsEqual(0);
        // The hand gives nothing of a carried pile as a record, so no click takes a card out of it or puts one in.
        AssertObject(_hand.Peek()).IsNull();
        AssertObject(_hand.TakeLast()).IsNull();
        AssertThat(pile.Count).IsEqual(PileCount);
    }

    [TestCase]
    public void ADeckIsNotCarriedWhole()
    {
        var deck = CardBundle.Create(CardBundleKind.Deck, Records(5));
        _world.AddChild(deck);

        AssertBool(_hand.CanTake(deck)).IsFalse();
        AssertBool(_hand.TryTake(deck)).IsFalse();
        AssertThat(_hand.Count).IsEqual(0);
    }

    // E5: level, straight ahead and low: the top of the mound well below the middle of the view, where the crosshair
    // aims, and above its bottom edge, so the room shows above it; its near rim in front of the eye; and the same faces
    // lying on it as on the floor. A bigger pile is carried further out and lower, so it never fills the view.
    [TestCase(CardBundleRules.MostLooseCards + 1)]
    [TestCase(PileCount)]
    [TestCase(1000)]
    public void APileIsCarriedLevelAndLowInTheViewWithItsFacesShowing(int count)
    {
        var pile = MakePile(count);
        var faces = pile.ShownCards.Keys.OrderBy(index => index).ToArray();

        AssertBool(_hand.TryTake(pile)).IsTrue();

        AssertBool(pile.GetParent() == _anchor).IsTrue();
        AssertBool(pile.Basis.IsEqualApprox(Basis.Identity)).IsTrue();
        AssertThat(pile.Position.X).IsEqual(0f);
        var top = pile.Position + Vector3.Up * CardBundleRules.PileHeight(count);
        var topBelowMiddle = Mathf.RadToDeg(Mathf.Atan2(-top.Y, -top.Z));
        AssertThat(topBelowMiddle).IsBetween(15f, _anchor.Fov / 2f - 5f);
        AssertThat(pile.Position.Z + CardBundleRules.PileRadius(count)).IsLess(-0.3f);
        AssertThat(pile.ShownCards.Keys.OrderBy(index => index).ToArray()).IsEqual(faces);
        AssertThat(faces.Length).IsEqual(Math.Min(count, PileFaces.FacesShown));
        AssertBool(pile.GetNode<Node3D>("Look").Visible).IsTrue();
    }

    // E2 at the hand: Q sets the pile down whole, level and turned to the player's heading though the view looks down
    // and to the side, along the view as far as any item goes (its rim is clear of the player there), with the layers
    // it had on the floor.
    [TestCase]
    public void QSetsTheCarriedPileDownWholeAndLevelWithItsOwnLayers()
    {
        var pile = MakePile(PileCount);
        var layer = pile.CollisionLayer;
        var mask = pile.CollisionMask;
        var seed = pile.PileSeed;
        var top = pile.Peek();
        AssertBool(_hand.TryTake(pile)).IsTrue();
        _anchor.Rotation = new Vector3(Mathf.DegToRad(-10f), Mathf.DegToRad(90f), 0f);

        _qPress!.Invoke();

        AssertThat(_hand.Count).IsEqual(0);
        AssertBool(pile.GetParent() == _cardSpawner).IsTrue();
        AssertBool(pile.IsHeld).IsFalse();
        AssertThat(pile.Count).IsEqual(PileCount);
        AssertThat(pile.PileSeed).IsEqual(seed);
        AssertThat(pile.Peek()).IsEqual(top);
        AssertThat(pile.CollisionLayer).IsEqual(layer);
        AssertThat(pile.CollisionMask).IsEqual(mask);
        AssertBool(pile.Freeze).IsFalse();
        AssertBool(pile.GlobalBasis.Y.IsEqualApprox(Vector3.Up)).IsTrue();
        AssertBool((-pile.GlobalBasis.Z).IsEqualApprox(-_anchor.GlobalBasis.Z.Slide(Vector3.Up).Normalized()))
            .IsTrue();
        AssertBool(pile.GlobalPosition.IsEqualApprox(-_anchor.GlobalBasis.Z * _hand.PutDownDistance)).IsTrue();
    }

    // A pile whose rim would reach the player at the usual distance goes down further out along the heading: a wide
    // one looking ahead, and any one looking down at the floor, as E2 does (48 degrees), where the usual distance
    // along the view lies nearer the player. It goes down as low as the view would put it.
    [TestCase(1000, 0f)]
    [TestCase(PileCount, -48f)]
    [TestCase(1000, -48f)]
    [TestCase(PileCount, -85f)]
    public void QSetsAPileDownWithItsRimClearOfThePlayer(int count, float pitch)
    {
        var pile = MakePile(count);
        AssertBool(_hand.TryTake(pile)).IsTrue();
        _anchor.Rotation = new Vector3(Mathf.DegToRad(pitch), Mathf.DegToRad(30f), 0f);
        var heading = -_anchor.GlobalBasis.Z.Slide(Vector3.Up).Normalized();
        var drop = (-_anchor.GlobalBasis.Z * _hand.PutDownDistance).Y;

        _qPress!.Invoke();

        var flat = new Vector2(pile.GlobalPosition.X, pile.GlobalPosition.Z);
        var rim = flat.Length() - CardBundleRules.PileRadius(count);
        AssertThat(rim).IsGreater(CapsuleRadius);
        AssertThat(flat.Normalized().Dot(new Vector2(heading.X, heading.Z))).IsGreater(0.999f);
        AssertThat(pile.GlobalPosition.Y).IsEqualApprox(drop, 0.001f);
    }

    private CardBundle MakePile(int count)
    {
        var pile = CardBundle.Create(CardBundleKind.Pile, Records(count));
        _world.AddChild(pile);
        return pile;
    }

    private static IEnumerable<StoredCard> Records(int count) =>
        Enumerable.Range(0, count).Select(i => new StoredCard(null, i, i + 1));

    private CardController MakeCard()
    {
        var card = new CardController { Name = "Card" };
        card.AddChild(new CollisionShape3D { Name = "CardCollision", Shape = new BoxShape3D() });
        card.AddChild(new CardDesigner { Name = "Designer" });
        _world.AddChild(card);
        return card;
    }
}
