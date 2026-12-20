using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Card.Components;
using Godot;
using CardCleaner.Scripts.Features.Shop.Checkout;
using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     The shelf items a customer is carrying. A body is held out of the scene tree while carried, so the level's
///     triggers cannot claim it again. A <see cref="CarryLedger{TItem}" /> keeps the order and the offers.
/// </summary>
internal sealed class CarriedStock
{
    private readonly CarryLedger<Carried> _ledger = new();

    private sealed record Carried(RigidBody3D Body, ShelfLevel Level);

    public int Count => _ledger.Count;

    /// <summary>The offers of everything carried, in the order it was taken.</summary>
    public IReadOnlyList<ShelfOffer> Offers() => _ledger.Offers();

    /// <summary>A still copy of every carried item, in the order of <see cref="Offers" />.</summary>
    public List<StockItemLook?> Looks() => _ledger.Items()
        .Select(item => GodotObject.IsInstanceValid(item.Body) ? StockItemLook.Capture(item.Body) : null)
        .ToList();

    /// <summary>
    ///     Takes the level's last item (<see cref="ShelfLevel.Last" />), so the rest stays where it lies. False when
    ///     the level is empty or its seat does not give it up.
    /// </summary>
    public bool TryTake(ShelfLevel level, ShelfOffer offer)
    {
        if (level.Last is not { } body || body.GetParent() is not DeckSlot seat || !seat.ReleaseCard(body))
            return false;

        seat.RemoveChild(body);
        _ledger.Add(new Carried(body, level), offer);
        return true;
    }

    /// <summary>Puts every item back on its level; one whose level is gone or refuses it is freed.</summary>
    public void ReturnToSlots()
    {
        foreach (var item in Valid())
        {
            if (!GodotObject.IsInstanceValid(item.Level))
            {
                item.Body.Free();
                continue;
            }

            // In the tree under the level first: a level takes only a body in play.
            item.Level.AddChild(item.Body);
            if (!item.Level.TryLock(item.Body))
                item.Body.Free();
        }

        _ledger.Clear();
    }

    // The carried bodies are out of the tree, so QueueFree would still free them, but Free is exact and immediate.
    public void Free()
    {
        foreach (var item in Valid())
            item.Body.Free();

        _ledger.Clear();
    }

    private List<Carried> Valid() => _ledger.Items().Where(item => GodotObject.IsInstanceValid(item.Body)).ToList();
}
