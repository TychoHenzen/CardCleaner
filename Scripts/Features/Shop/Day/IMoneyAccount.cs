using Saveable;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The money balance as its scene node holds it: the service the node registers, plus the save.
///     MoneyAccounts.Create builds one, so a node never names the class behind it.
/// </summary>
public interface IMoneyAccount : IMoneyService
{
    const int DefaultStartingBalance = 500;

    void Save(NodeSave save);

    /// <summary>Restores a saved balance; a save without one keeps the current balance.</summary>
    void Load(NodeSave save);
}
