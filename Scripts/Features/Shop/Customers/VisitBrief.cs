using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Checkout;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>
///     What one fresh customer is told: the picks it plans, how it pays, the look to wear (null for none), the point
///     to browse at when the plan is empty (null otherwise), and the offers it claimed.
/// </summary>
internal sealed record VisitBrief(
    IReadOnlyList<PlannedPick> Plan,
    PaymentMethod Method,
    int? Look,
    Vector3? Browse,
    IReadOnlyList<string> Claims);
