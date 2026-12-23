using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>Builds expansion books, so the service holds an <see cref="IExpansionBook" /> and never names the
/// class.</summary>
public static class ExpansionBooks
{
    /// <summary>A book over the lots, none owned.</summary>
    public static IExpansionBook Create(IReadOnlyList<ExpansionLot> lots) =>
        new ExpansionBook(new ExpansionPlan(lots, new HashSet<string>(StringComparer.Ordinal)));
}
