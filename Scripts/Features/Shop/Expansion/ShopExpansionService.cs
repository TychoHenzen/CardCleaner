using System;
using System.Linq;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using Saveable;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Expansion;

/// <summary>
///     Sells the storefront expansion lots. The lots come from the exported <see cref="Catalog" /> and are bought in
///     purchase order; the owned set lives in an immutable <see cref="ExpansionPlan" />. A lot is refused as Locked
///     when its unlock is not reached, or when no progression service is present (fails closed). Money is charged
///     only after the plan accepts the purchase, so a refused purchase charges nothing.
/// </summary>
[Service(typeof(IShopExpansion))]
public partial class ShopExpansionService : Node, IShopExpansion, IDependent, ILoadsFirst
{
    private const string OwnedKey = "owned";
    private IServiceResolver? _services;
    private IExpansionBook? _book;

    [Export]
    public ExpansionLotCatalog? Catalog { get; set; }

    /// <summary>Resolved through the injected service resolver at startup; assignable directly in tests.</summary>
    public IMoneyService? Money { get; set; }

    /// <summary>Resolved through the injected service resolver at startup; assignable directly in tests.</summary>
    public IShopProgression? Progression { get; set; }

    /// <summary>Raised once for each lot bought, with the lot's id.</summary>
    public event Action<string>? Opened;

    public StringName UniqueID => "expansions";

    /// <summary>The lots in purchase order and which of them are owned, as of now.</summary>
    // ASSUMPTION (Medium): the catalog is converted once to ExpansionLot records on the first read of Plan.
    // Assign Catalog before the first purchase; a later change is not seen.
    public ExpansionPlan Plan => Book.Plan;

    public int ExtraCustomersPerDay => Book.ExtraCustomersPerDay;

    private IExpansionBook Book => _book ??= ExpansionBooks.Create((Catalog?.Lots ?? []).Select(ToLot).ToList());

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IMoneyService>(money => Money ??= money);
        _services.Get<IShopProgression>(progression => Progression ??= progression);
    }

    /// <summary>
    ///     Buys a lot when the plan accepts it, the progression has its unlock and the balance covers its price.
    ///     A refused purchase charges nothing and raises nothing.
    /// </summary>
    public PurchaseOutcome TryBuy(string lotId)
    {
        var lot = Plan.Lots.FirstOrDefault(candidate => candidate.Id == lotId);
        var unlocked = lot is not null && Progression is { } progression && progression.IsUnlocked(lot.UnlockId);
        var outcome = Book.TryBuy(lotId, unlocked, Money);
        if (outcome == PurchaseOutcome.Bought)
            Opened?.Invoke(lotId);
        return outcome;
    }

    public void Save(NodeSave save) => save.SetOrAddProperty(OwnedKey, Book.OwnedJson());

    public void Load(NodeSave save)
    {
        var saved = SavedIdList.Read(save, OwnedKey, "Expansion");
        if (saved is null)
            return;

        foreach (var id in Book.Restore(saved))
            Opened?.Invoke(id);
    }

    private static ExpansionLot ToLot(ExpansionLotData data) =>
        new(data.Id, data.Order, data.Price, data.UnlockId, data.DailyRent, data.ExtraCustomers, data.DisplayName,
            data.StorefrontMinX);
}
