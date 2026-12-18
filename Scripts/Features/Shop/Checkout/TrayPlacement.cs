namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>Where one item goes on the tray: its item spot, and its height above the spot's marker.</summary>
public readonly record struct TrayPlacement(int ItemId, int Spot, float Lift, IStockLook? Look);
