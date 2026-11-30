using System;
using Saveable;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The shop's money balance. <see cref="MoneyService" /> is the node that saves it and registers it for the scene;
///     it holds it as an <see cref="IMoneyAccount" />.
/// </summary>
public sealed class MoneyAccount : IMoneyAccount
{
    private const string BalanceKey = "balance";

    public MoneyAccount(int startingBalance) => Balance = startingBalance;

    public MoneyAccount() : this(IMoneyAccount.DefaultStartingBalance)
    {
    }

    public int Balance { get; private set; }

    public event Action<int>? BalanceChanged;

    public bool CanAfford(int amount) => amount >= 0 && Balance >= amount;

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || !CanAfford(amount))
            return false;

        Balance -= amount;
        BalanceChanged?.Invoke(Balance);
        return true;
    }

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        Balance += amount;
        BalanceChanged?.Invoke(Balance);
    }

    public void Save(NodeSave save) => save.SetOrAddProperty(BalanceKey, Balance);

    /// <summary>
    ///     Restores a saved balance; a save without one keeps the current balance. JSON numbers come back as long, so
    ///     the balance is read as long and clamped into the int range.
    /// </summary>
    public void Load(NodeSave save)
    {
        if (!save.TryGetProperty<long>(BalanceKey, out var saved))
            return;

        Balance = (int)Math.Clamp(saved, 0, int.MaxValue);
        BalanceChanged?.Invoke(Balance);
    }
}
