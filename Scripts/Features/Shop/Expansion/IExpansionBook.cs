using System.Collections.Generic;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>The storefront lots and which of them the shop owns. It decides every purchase and what a save
/// holds.</summary>
public interface IExpansionBook
{
    /// <summary>The lots in purchase order and the owned ones.</summary>
    ExpansionPlan Plan { get; }

    /// <summary>Extra customers a day that the owned lots bring.</summary>
    int ExtraCustomersPerDay { get; }

    /// <summary>
    ///     Buys the lot when the plan allows it, the progression has its unlock and the money can be spent, and
    ///     owns it. Without a progression the lot is locked. Returns the outcome, and
    ///     <see cref="PurchaseOutcome.Bought" /> only when the money was taken.
    /// </summary>
    PurchaseOutcome TryBuy(string lotId, IShopProgression? progression, IMoneyService? money);

    /// <summary>The owned lot ids in a stable order, as the save writes them.</summary>
    string OwnedJson();

    /// <summary>
    ///     Owns exactly the saved lots the plan knows, logging each unknown id, and returns the owned lot ids in
    ///     purchase order.
    /// </summary>
    IReadOnlyList<string> Restore(IReadOnlyList<string> saved);
}
