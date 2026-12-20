using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Checkout;

/// <summary>What bagging an item does to the stack: the props above it that sink.</summary>
public readonly record struct TrayScan(IReadOnlyList<TraySettle> Settles);
