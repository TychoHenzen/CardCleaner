namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>What the Add button of a Stock card reads and whether it works.</summary>
/// <param name="Text">The button text.</param>
/// <param name="Disabled">Whether pressing is refused.</param>
/// <param name="Unsellable">Whether the item has no scene or no positive price, so it is never for sale.</param>
public readonly record struct CardButton(string Text, bool Disabled, bool Unsellable);
