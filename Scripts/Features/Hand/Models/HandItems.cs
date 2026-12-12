using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     The order and capacity rules of the player's one hand, over any kind of entry (the hand node keeps its live
///     bodies here; the unit tests keep plain values). The items lie in one stack, and the top item is the front item
///     that every hand action applies to: a taken item goes on top, and turning the stack (the wheel) brings the item
///     under the top up while the old top goes to the bottom. A card or a booster pack takes one place and the hand
///     holds at most <see cref="MostPlaces" />; an exclusive item (a booster box or a cardboard box) is taken only into
///     an empty hand and is then its only item.
/// </summary>
public sealed class HandItems<T> where T : notnull
{
    /// <summary>The most places the hand holds.</summary>
    public const int MostPlaces = 100;

    private readonly List<T> _items = new();
    private readonly Func<T, bool> _isExclusive;

    /// <param name="isExclusive">Whether an entry takes the whole hand (a booster box or a cardboard box).</param>
    public HandItems(Func<T, bool> isExclusive)
    {
        _isExclusive = isExclusive;
    }

    /// <summary>The items from the bottom of the stack to the top.</summary>
    public IReadOnlyList<T> Items => _items;

    public int Count => _items.Count;

    /// <summary>The index of the front item, the top of the stack (the last item), or -1 while it is empty.</summary>
    public int FrontIndex => _items.Count - 1;

    /// <summary>The front item, or the default value while the hand is empty.</summary>
    public T? Front => _items.Count > 0 ? _items[^1] : default;

    /// <summary>Whether the hand's only item is a booster box or a cardboard box.</summary>
    public bool HoldsExclusive => _items.Count == 1 && _isExclusive(_items[0]);

    /// <summary>How many more one-place items the hand takes now.</summary>
    public int Room => HoldsExclusive ? 0 : MostPlaces - _items.Count;

    /// <summary>
    ///     How many one-place items the hand would take once its front item has left it: the room a booster opened in
    ///     front has for its cards. An empty hand has its whole room.
    /// </summary>
    public int RoomOnceFrontLeaves => _items.Count == 0 ? MostPlaces : MostPlaces - (_items.Count - 1);

    /// <summary>Whether <paramref name="item" /> may join the hand now.</summary>
    public bool CanAdd(T item)
    {
        if (_items.Count == 0)
            return true;
        return !_isExclusive(item) && !HoldsExclusive && _items.Count < MostPlaces;
    }

    /// <summary>
    ///     Puts <paramref name="item" /> on top of the stack, where it is the front item, and leaves the items under it
    ///     in their order; returns false when it may not join.
    /// </summary>
    public bool Add(T item)
    {
        if (!CanAdd(item))
            return false;
        _items.Add(item);
        return true;
    }

    /// <summary>
    ///     Removes <paramref name="item" /> and leaves the rest in their order, so removing the top makes the item
    ///     under it the front; returns false when the hand does not hold it.
    /// </summary>
    public bool Remove(T item) => _items.Remove(item);

    /// <summary>
    ///     Turns the stack by <paramref name="step" /> places: +1 (wheel up) sends the top item to the bottom, so the
    ///     item under it comes to the top; -1 (wheel down) brings the bottom item to the top.
    /// </summary>
    public void Rotate(int step)
    {
        var count = _items.Count;
        var shift = count < 2 ? 0 : (step % count + count) % count;
        if (shift == 0)
            return;

        // Every item moves up the stack by shift places, and the ones that pass the top wrap round to the bottom.
        var passingTheTop = _items.GetRange(count - shift, shift);
        _items.RemoveRange(count - shift, shift);
        _items.InsertRange(0, passingTheTop);
    }
}
