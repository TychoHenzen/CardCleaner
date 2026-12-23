namespace CardCleaner.Scripts.Features.Shop.Progression;

/// <summary>Builds XP ledgers, so a node holds an <see cref="IXpLedger" /> and never names the class behind
/// it.</summary>
public static class XpLedgers
{
    /// <summary>A ledger at 0 XP over the shipped level curve and unlock rows.</summary>
    public static IXpLedger Create() => new XpLedger(ShopLevelTable.Default, UnlockCatalog.Default);

    /// <summary>A ledger at 0 XP over the given level curve and unlock rows.</summary>
    public static IXpLedger Create(ShopLevelTable levels, UnlockCatalog unlocks) => new XpLedger(levels, unlocks);
}
