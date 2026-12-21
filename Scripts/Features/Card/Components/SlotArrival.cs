using CardCleaner.Scripts.Features.Shop.Shelves;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     A body that entered a slot's trigger: what it is as stock (null for anything a slot never holds), whether it
///     is free stock (<see cref="DeckSlotRules.IsFree" />) and whether the slot already holds it.
/// </summary>
public readonly record struct SlotArrival(StockKind? Stock, bool Free, bool AlreadyHere);
