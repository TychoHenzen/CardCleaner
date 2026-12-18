namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>One prop that sinks by <paramref name="Drop" /> because the item under it was bagged.</summary>
public readonly record struct TraySettle(int ItemId, float Drop);
