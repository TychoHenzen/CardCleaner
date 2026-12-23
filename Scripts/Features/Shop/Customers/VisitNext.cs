namespace CardCleaner.Scripts.Features.Shop.Customers;

/// <summary>What a customer does once it has stood still for a figure's action or its browse time.</summary>
internal enum VisitNext
{
    None,
    NextPick,
    LeaveEmptyHanded,
    StartLeaving,
    HandOver,
}
