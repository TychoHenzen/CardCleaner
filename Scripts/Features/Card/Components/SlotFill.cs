using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     What a slot holds right now: the shelf kind it sits on, its capacity, how many bodies it holds and the stock
///     of those bodies (null while empty). A slot holds one kind of stock at a time.
/// </summary>
public readonly record struct SlotFill(ShelfKind Kind, int Capacity, int Count, StockKind? Held);
