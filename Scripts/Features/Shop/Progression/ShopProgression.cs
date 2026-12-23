using System;
using CardCleaner.Scripts.Core.DependencyInjection;
using Godot;
using Saveable;

namespace CardCleaner.Scripts.Features.Shop.Progression;

/// <summary>
///     The shop's XP total, saved with the slot. Each checkout adds the XP its amount paid earns, and the level
///     curve and unlock rows in the pure models decide what that total opens. Place it in a scene under an
///     AutoServiceProvider.
/// </summary>
[Service(typeof(IShopProgression))]
public partial class ShopProgression : Node, IShopProgression, ISaveable
{
    private readonly IXpLedger _ledger = XpLedgers.Create();

    public StringName UniqueID => "shop_progression";

    public int Xp => _ledger.Xp;

    public int Level => _ledger.Level;

    public float Progress => _ledger.Progress;

    public bool AtMaxLevel => _ledger.AtMaxLevel;

    public event Action? ProgressChanged;

    public void AwardCheckout(int amountPaid)
    {
        if (_ledger.AwardCheckout(amountPaid) > 0)
            ProgressChanged?.Invoke();
    }

    public int? RequiredLevel(string id) => _ledger.RequiredLevel(id);

    public bool IsUnlocked(string id) => _ledger.IsUnlocked(id);

    public void Save(NodeSave save) => save.SetOrAddProperty(XpSaveFormat.Key, _ledger.Xp);

    /// <summary>
    ///     Restores the XP total through <see cref="XpSaveFormat.Read" />, which fails the load before the XP changes
    ///     when the entry is not a whole number.
    /// </summary>
    public void Load(NodeSave save)
    {
        var found = save.TryGetProperty<object>(XpSaveFormat.Key, out var raw);
        _ledger.Restore(XpSaveFormat.Read(found, raw));
        ProgressChanged?.Invoke();
    }
}
