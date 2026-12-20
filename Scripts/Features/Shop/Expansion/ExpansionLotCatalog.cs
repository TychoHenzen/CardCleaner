using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Core.Resources;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>
///     The storefront expansion lots as authored in a resource file, one <see cref="ExpansionLotData" /> per lot.
///     Further lots are one more entry here plus an authored lot node in the shop scene.
/// </summary>
[GlobalClass]
public partial class ExpansionLotCatalog : PinnedResource
{
    /// <summary>The lots, in any order; the purchase order is each lot's own order.</summary>
    [Export]
    public ExpansionLotData[] Lots { get; set; } = [];

    /// <summary>The lots as the plain records the plan works on.</summary>
    public IReadOnlyList<ExpansionLot> ToLots() => Lots.Select(lot => lot.ToLot()).ToList();
}
