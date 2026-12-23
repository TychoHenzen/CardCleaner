using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>One lot card of the Expansions app: its text lines top to bottom, and whether it offers Buy.</summary>
public sealed record ExpansionRow(ExpansionLot Lot, IReadOnlyList<string> Lines, bool CanBuy);
