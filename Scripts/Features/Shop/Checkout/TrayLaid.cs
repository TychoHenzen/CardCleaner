using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>The tray's placements, and the copies that had no item to belong to and need freeing.</summary>
public readonly record struct TrayLaid(IReadOnlyList<TrayPlacement> Placements, IReadOnlyList<IStockLook> Spare);
