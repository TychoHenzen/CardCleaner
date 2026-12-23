namespace CardCleaner.Scripts.Features.Shop.Progression;

/// <summary>The shop's XP total, and the level and unlocks it opens.</summary>
public interface IXpLedger
{
    int Xp { get; }

    int Level { get; }

    /// <summary>Fraction of the current level already earned, from 0 to 1.</summary>
    float Progress { get; }

    bool AtMaxLevel { get; }

    /// <summary>Adds the XP a checkout of <paramref name="amountPaid" /> earns and returns it. A non-positive result
    /// changes nothing.</summary>
    int AwardCheckout(int amountPaid);

    /// <summary>Sets the total, clamped into the allowed range.</summary>
    void Restore(int xp);

    /// <summary>The level that unlocks the id, or null when the id has no unlock row.</summary>
    int? RequiredLevel(string id);

    /// <summary>True when the id has an unlock row and the shop is at or above that row's level.</summary>
    bool IsUnlocked(string id);
}
