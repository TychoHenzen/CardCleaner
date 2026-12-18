using Godot;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     What the checkout decisions need to know about a copy of a stock item: how big it lies on the counter. The
///     copy's nodes, and freeing them, stay behind <see cref="StockItemLook" />.
/// </summary>
public interface IStockLook
{
    /// <summary>The copy's size once laid on the counter.</summary>
    Vector3 Size { get; }
}
