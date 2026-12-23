using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Features.Packs.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Ordering;

/// <summary>
///     The wholesale cost of each sealed product: the price of its row in the order catalog the shop buys stock from.
///     Place it in a scene under an AutoServiceProvider. It saves nothing.
/// </summary>
[Service(typeof(IWholesaleCosts))]
public partial class WholesaleCosts : Node, IWholesaleCosts
{
    /// <summary>The catalog the shop orders stock from; its prices are the wholesale costs.</summary>
    [Export]
    public OrderCatalog? Wholesale { get; set; }

    public int? WholesaleFor(CardContainerKind kind)
    {
        return Wholesale == null
            ? null
            : WholesalePrices.PriceOf(ProductIds.IdOf(kind), Wholesale.Items.Select(item => (item.Id, item.Price)));
    }
}
