using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Customers;
using Godot;

namespace CardCleaner.Tests.Features.Shop.Customers;

/// <summary>
///     One <see cref="CustomerVisit" /> over <see cref="FakeShelves" />, with a handoff set and a complaint log, and
///     the points and picks the visit tests share.
/// </summary>
internal sealed class VisitRig
{
    public static readonly Vector3 Counter = new(0f, 0f, 5f);
    public static readonly Vector3 Exit = new(9f, 0f, 9f);
    public static readonly Vector3 StandA = new(1f, 0f, 1f);
    public static readonly Vector3 StandB = new(2f, 0f, 2f);
    public static readonly Vector3 LevelA = new(1f, 1f, 2f);
    public static readonly Vector3 LevelB = new(2f, 1f, 3f);

    public VisitRig()
    {
        Visit = new CustomerVisit(Shelves, () => "customer") { HasHandoff = true, Complaints = Log };
    }

    public FakeShelves Shelves { get; } = new();

    public ComplaintLog Log { get; } = new();

    public CustomerVisit Visit { get; }

    public static PlannedPick Buy(string id, int price = 4) =>
        new(new ShelfOffer(id, price, price), new BuyOutcome(true, null));

    public static PlannedPick Refuse(string id) =>
        new(new ShelfOffer(id, 9, 4), new BuyOutcome(false, RefusalReason.PriceTooHigh));

    // The effect types are internal, which GdUnit's dynamic AssertThat cannot read, so compare them as booleans.
    public static void AssertEffect(VisitEffect actual, VisitEffect expected) =>
        AssertBool(actual == expected).OverrideFailureMessage($"expected {expected}, but was {actual}").IsTrue();

    public static void AssertEffect(VisitEffectKind actual, VisitEffectKind expected) =>
        AssertBool(actual == expected).OverrideFailureMessage($"expected {expected}, but was {actual}").IsTrue();

    public void Deconstruct(out CustomerVisit visit, out FakeShelves shelves, out ComplaintLog log) =>
        (visit, shelves, log) = (Visit, Shelves, Log);

    public sealed class ComplaintLog : IComplaintLog
    {
        public List<string> Reasons { get; } = new();

        public void Add(string reason) => Reasons.Add(reason);
    }
}
