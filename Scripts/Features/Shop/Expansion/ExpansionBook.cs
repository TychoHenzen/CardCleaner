using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

internal sealed class ExpansionBook(ExpansionPlan plan) : IExpansionBook
{
    public ExpansionPlan Plan { get; private set; } = plan;

    public int ExtraCustomersPerDay => ExpansionEffects.ExtraCustomers(Plan);

    public PurchaseOutcome TryBuy(string lotId, IShopProgression? progression, IMoneyService? money)
    {
        var lot = Plan.Lots.FirstOrDefault(candidate => candidate.Id == lotId);
        if (lot is null)
            return PurchaseOutcome.Unknown;

        var unlocked = progression?.IsUnlocked(lot.UnlockId) ?? false;
        var outcome = Plan.Decide(lotId, unlocked, money?.Balance ?? 0);
        if (outcome != PurchaseOutcome.Bought)
            return outcome;
        if (money is null || !money.TrySpend(lot.Price))
            return PurchaseOutcome.Unaffordable;

        Plan = Plan.With(lotId);
        return PurchaseOutcome.Bought;
    }

    public string OwnedJson() => JsonSerializer.Serialize(Plan.Owned.Order(StringComparer.Ordinal).ToList());

    public IReadOnlyList<string> Restore(IReadOnlyList<string> saved)
    {
        var known = Plan.Lots.Select(lot => lot.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in saved.Where(id => !known.Contains(id)))
            ILog.Warning($"Expansion save names an unknown lot '{id}'; ignored");

        Plan = new ExpansionPlan(Plan.Lots, saved.Where(known.Contains).ToHashSet(StringComparer.Ordinal));
        return Plan.Lots.Where(lot => Plan.Owned.Contains(lot.Id)).Select(lot => lot.Id).ToList();
    }
}
