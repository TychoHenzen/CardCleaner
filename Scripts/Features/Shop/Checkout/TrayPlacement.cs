namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>
///     Where one item goes on the tray: its item spot, and its height above the spot's marker. When
///     <paramref name="OnSpot" /> is false the counter has no item spots, and the item stands at the counter's own
///     origin instead.
/// </summary>
public readonly record struct TrayPlacement(int ItemId, int Spot, float Lift, IStockLook? Look, bool OnSpot = true);
