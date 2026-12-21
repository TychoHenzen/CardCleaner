using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using Saveable;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Staff;

/// <summary>
///     Hires and dismisses the shop's staff. The roles come from the exported <see cref="Catalog" />; the roster, the
///     hire rules and the fee are the <see cref="Model" />'s. This node resolves the money and progression services,
///     forwards to the model and writes and reads its hired ids in the save.
/// </summary>
[Service(typeof(IStaffService))]
public partial class StaffService : Node, IStaffService, IDependent, ISaveable
{
    private const string HiredKey = "hired";
    private static readonly IReadOnlyDictionary<string, StaffRole> NoRoles = new Dictionary<string, StaffRole>();

    private IServiceResolver? _services;

    public StaffService()
    {
        Model = StaffHirings.Create(() => Catalog?.ToRoles() ?? NoRoles);
        Model.Changed += () => Changed?.Invoke();
    }

    /// <summary>The roles the shop sells, in any order. Assign it before the first hire.</summary>
    [Export]
    public StaffCatalog? Catalog { get; set; }

    /// <summary>The staff rules and the roster.</summary>
    public IStaffHiring Model { get; }

    /// <summary>Resolved through the injected service resolver at startup; assignable directly in tests.</summary>
    public IMoneyService? Money
    {
        get => Model.Money;
        set => Model.Money = value;
    }

    /// <summary>Resolved through the injected service resolver at startup; assignable directly in tests.</summary>
    public IShopProgression? Progression
    {
        get => Model.Progression;
        set => Model.Progression = value;
    }

    /// <summary>Raised after a hire, a dismissal or a load changes the roster.</summary>
    public event Action? Changed;

    public StringName UniqueID => "staff";

    public IReadOnlyList<StaffRole> HiredRoles => Model.HiredRoles;

    public IReadOnlyList<StaffRoleView> Roles => Model.Roles;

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

    public bool IsHired(string roleId) => Model.IsHired(roleId);

    public StaffResult Hire(string roleId) => Model.Hire(roleId);

    public StaffResult Dismiss(string roleId) => Model.Dismiss(roleId);

    /// <summary>Saves the hired role ids, in hire order, as one JSON list.</summary>
    public void Save(NodeSave save) => save.SetOrAddProperty(HiredKey, Model.SaveHired());

    /// <summary>
    ///     Replaces the hired roles with the saved ids that the catalog still holds. A save with no entry (an older
    ///     save) leaves the roster as it is. An entry that is there but is not a JSON list throws
    ///     <see cref="FormatException" /> before the roster changes, so the load fails and the slot keeps the entry
    ///     (<see cref="SavedIdList" />).
    /// </summary>
    public void Load(NodeSave save)
    {
        var saved = SavedIdList.Read(save, HiredKey, "Staff");
        if (saved is not null)
            Model.RestoreHired(saved);
    }
}
