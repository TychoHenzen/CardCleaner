using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Shop.Progression;

internal sealed class XpLedger(ShopLevelTable levels, UnlockCatalog unlocks) : IXpLedger
{
    public int Xp { get; private set; }

    public int Level => levels.LevelFor(Xp);

    public float Progress => levels.Progress(Xp);

    public bool AtMaxLevel => Level == levels.MaxLevel;

    public int AwardCheckout(int amountPaid)
    {
        var gain = CheckoutXp.For(amountPaid);
        if (gain <= 0)
            return 0;

        Xp = (int)Math.Min((long)Xp + gain, XpSaveFormat.MaxXp);
        ILog.Print($"Shop XP +{gain}, total {Xp}");
        return gain;
    }

    public void Restore(int xp) => Xp = Math.Clamp(xp, 0, XpSaveFormat.MaxXp);

    public int? RequiredLevel(string id) => unlocks.RequiredLevel(id);

    public bool IsUnlocked(string id) => RequiredLevel(id) is { } required && Level >= required;
}
