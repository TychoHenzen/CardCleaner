namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     Builds money balances, so a node holds an <see cref="IMoneyAccount" /> and never names the class behind it.
/// </summary>
public static class MoneyAccounts
{
    public static IMoneyAccount Create(int startingBalance) => new MoneyAccount(startingBalance);
}
