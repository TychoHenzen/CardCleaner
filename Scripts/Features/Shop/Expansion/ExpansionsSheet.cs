using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>What the Expansions app shows: the lot cards and the message after a purchase.</summary>
public static class ExpansionsSheet
{
    /// <summary>The message when no expansion service is there to buy from.</summary>
    public const string Unavailable = "Expansions are unavailable right now.";

    /// <summary>The cards of the plan's lots in purchase order. The next lot offers Buy.</summary>
    public static IReadOnlyList<ExpansionRow> Rows(ExpansionPlan plan, IShopProgression? progression)
    {
        var rows = new List<ExpansionRow>();
        ExpansionLot? previous = null;
        foreach (var lot in plan.Lots)
        {
            var lines = new List<string>
            {
                lot.DisplayName,
                $"Price {lot.Price}",
                $"Rent {lot.DailyRent}",
                $"+{lot.ExtraCustomers} customers",
                StateOf(lot, plan, previous)
            };
            if (LockText(lot, plan, progression) is { } locked)
                lines.Add(locked);

            rows.Add(new ExpansionRow(lot, lines, lot.Id == plan.Next?.Id));
            previous = lot;
        }

        return rows;
    }

    /// <summary>The line that tells the player what a purchase came to.</summary>
    public static string MessageFor(PurchaseOutcome outcome, ExpansionLot lot, int? requiredLevel) => outcome switch
    {
        PurchaseOutcome.Bought => $"Bought {lot.DisplayName}. Its wall is open.",
        PurchaseOutcome.OutOfOrder => "Buy the earlier lots first.",
        PurchaseOutcome.Locked => requiredLevel is int level
            ? $"Reach shop level {level} to buy {lot.DisplayName}."
            : $"{lot.DisplayName} is not open to buy yet.",
        PurchaseOutcome.Unaffordable => $"Not enough money: {lot.Price} needed.",
        PurchaseOutcome.AlreadyOwned => $"{lot.DisplayName} is already owned.",
        PurchaseOutcome.Unknown => "That lot does not exist.",
        _ => "The purchase was refused.",
    };

    private static string StateOf(ExpansionLot lot, ExpansionPlan plan, ExpansionLot? previous)
    {
        if (plan.Owned.Contains(lot.Id))
            return "Owned";
        if (lot.Id == plan.Next?.Id)
            return "Next";
        // Neither owned nor next, so the next lot comes earlier in the order and this lot has a predecessor.
        return $"After {previous!.DisplayName}";
    }

    // The level the lot needs while the shop is below it. A lot with no unlock row reads as plainly locked.
    private static string? LockText(ExpansionLot lot, ExpansionPlan plan, IShopProgression? progression)
    {
        if (plan.Owned.Contains(lot.Id) || (progression?.IsUnlocked(lot.UnlockId) ?? false))
            return null;
        var level = progression?.RequiredLevel(lot.UnlockId);
        return level is int required ? $"Locked level {required}" : "Locked";
    }
}
