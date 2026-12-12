using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Hand.Components;

/// <summary>
///     The player's one hand: cards and containers in one stack, or one carried pile, whose top item is the front item
///     that every hand action applies to (see <see cref="Models.HandItems{T}" /> for the order and capacity rules).
///     Held bodies hang under the hand anchor (the player's camera), frozen and on no collision layer. As an
///     <see cref="IItemStore" /> the hand peeks and takes its front item (a card, a booster pack, a booster box or a
///     cardboard box, each as its record), and a put builds the item's body and takes it in as the front.
/// </summary>
public interface IHand : IItemStore
{
    /// <summary>The group the player's hand joins, so a load can hand saved items back to it.</summary>
    const string GroupName = "hands";

    /// <summary>The most places a hand holds (<see cref="Models.HandItems{T}.MostPlaces" />).</summary>
    const int MostPlaces = Models.HandItems<Node3D>.MostPlaces;

    /// <summary>Every held body, from the bottom of the stack to the top.</summary>
    IReadOnlyList<Node3D> Items { get; }

    /// <summary>
    ///     The index of the front item in <see cref="Items" />, the top of the stack (the last), or -1 while the hand
    ///     is empty.
    /// </summary>
    int FrontIndex { get; }

    /// <summary>The front item, or null while the hand is empty.</summary>
    Node3D? Front { get; }

    /// <summary>How many more one-place items (cards, booster packs) the hand takes now.</summary>
    int Room { get; }

    /// <summary>
    ///     How many items like <paramref name="item" /> the hand takes now: none when it refuses it, one for a booster
    ///     box or cardboard box (which fills the hand), else <see cref="Room" />.
    /// </summary>
    int RoomFor(StoredItem item);

    /// <summary>
    ///     Whether a booster in front would open now: the hand has room for its cards once the booster has left it.
    /// </summary>
    bool FrontBoosterFits { get; }

    /// <summary>The held cards, from the bottom of the stack to the top.</summary>
    IReadOnlyList<RigidBody3D> Cards { get; }

    /// <summary>True while a booster opens in the hand; the hand then takes, gives and uses nothing.</summary>
    bool IsOpening { get; }

    /// <summary>The collision layer a card leaving the hand goes back on.</summary>
    uint CardCollisionLayer { get; }

    /// <summary>
    ///     Whether <paramref name="body" /> (a card, a sealed container, or a pile, which only an empty hand carries)
    ///     may join the hand now.
    /// </summary>
    bool CanTake(Node3D body);

    /// <summary>
    ///     Takes a card, a sealed container or a pile into the hand, on top of the items held, where it is the front
    ///     item; false when it may not join.
    /// </summary>
    bool TryTake(Node3D body);

    /// <summary>
    ///     Gives a held body, frozen where it hangs, to a holder that locks it at once (a shelf slot): moved under the
    ///     world node, then given its collision back. False when the hand lacks it or no world node is registered.
    /// </summary>
    bool HandOver(Node3D body);

    /// <summary>
    ///     Sets the front item down in front of the player (Q), short of any wall or furniture nearer than that; the
    ///     item under it becomes the front.
    /// </summary>
    bool PutFrontDown();

    /// <summary>
    ///     Throws the carried pile (the left button): it leaves the hand level, from where it hangs, short of any wall or
    ///     furniture nearer than that, and flies along the view at a speed that falls as it grows heavier. False when
    ///     the front item is not a pile.
    /// </summary>
    bool ThrowPile();

    /// <summary>
    ///     Lets go of a held card where it hangs, so it falls (X on the front card, and a completed drop). A card that
    ///     hangs behind a wall or furniture is first brought in front of it.
    /// </summary>
    bool ReleaseCard(RigidBody3D card);

    /// <summary>
    ///     Turns the stack by <paramref name="places" /> (the wheel): +1 sends the top item to the bottom and brings
    ///     the item under it up as the front, -1 brings the bottom item up.
    /// </summary>
    void Rotate(int places);

    /// <summary>
    ///     Turns the stack until the item at <paramref name="index" /> is on top, the front; false when there is none
    ///     (a save restore).
    /// </summary>
    bool SetFront(int index);

    /// <summary>
    ///     The right button on the front container: swings a cardboard box's flaps, empties a booster box into the
    ///     hand, or opens a booster whose cards fit once it has left. False for a card or when nothing happened.
    /// </summary>
    bool UseFront();

    /// <summary>
    ///     Takes the last item out of the held open cardboard box and sets it down where the player aims, within reach.
    ///     False when no open box with anything in it is held or nothing level is aimed at.
    /// </summary>
    bool PutOneDown();

    /// <summary>Throws the front item away: it leaves the hand and is freed. False when the hand is empty.</summary>
    bool DiscardFront();

    /// <summary>Lays the held items out: the fan with the front raised, or a carried box or pile.</summary>
    void PositionItems();

    /// <summary>Lays the held cards flat in front of the player while a drop is aimed.</summary>
    void PositionCardsForDrop();

    /// <summary>
    ///     Where each of <paramref name="items" />, one-place items from the bottom of the stack to the top, lies in
    ///     the hand's fan, in the hand anchor's frame: each one in front of the item under it by their thickness and a
    ///     clear gap, and the top item raised as the front item.
    /// </summary>
    IReadOnlyList<Transform3D> FanPoses(IReadOnlyList<Node3D> items);

    /// <param name="handAnchor">The node held bodies hang under: the player's camera.</param>
    void SetReferences(Node3D handAnchor);
}
