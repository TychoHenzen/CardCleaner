using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using CardCleaner.Scripts.Features.Shop.Customers;
using Saveable;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The shop day as its scene node holds it: the services the node registers, plus the frame tick, the save and
///     the wiring. ShopDays.Create builds one, so a node never names the class behind it.
/// </summary>
public interface IShopDay : IShopDayService, IComplaintLog
{
    const float DefaultOpeningMinutes = 480f;
    const float DefaultClosingMinutes = 1080f;
    const float DefaultDayLengthSeconds = 600f;

    /// <summary>Changing it moves the takings count to the new balance.</summary>
    IMoneyService? Money { get; set; }

    IDailyBillBook? Bills { get; set; }

    /// <summary>Saves the game when the day closes.</summary>
    ISaveGameCommand? SaveCommand { get; set; }

    /// <summary>True once the money and the bills are known, so the day can close.</summary>
    bool CanSettle { get; }

    /// <summary>
    ///     Asks the resolver for every service not yet assigned; each arrives when its scope is composed.
    /// </summary>
    void Resolve(IServiceResolver services);

    /// <summary>Moves the clock while open. Closes the shop when closing time is reached.</summary>
    void Tick(double delta);

    /// <summary>Writes the day and the debt; the clock and the takings are not saved.</summary>
    void Save(NodeSave save);

    /// <summary>
    ///     Restores the saved day and debt. A load always lands closed at opening time, so the report is never shown
    ///     again after a reload. A save with neither entry loads as day 1 with no debt; one with only one of them, or
    ///     one that cannot be read, throws <see cref="System.FormatException" /> and changes nothing, so the load fails
    ///     and the slot keeps its entries. <paramref name="owner" /> names the saved node in the message about a bad
    ///     save.
    /// </summary>
    void Load(NodeSave save, string owner);
}
