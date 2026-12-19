using System;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Tests.Features.Shop.Staff;

/// <summary>A progression that unlocks every id, except the one it is told to lock (which needs level 2).</summary>
internal sealed class StaffProgression(string? lockedId = null) : IShopProgression
{
    public int Xp => 0;

    public int Level { get; set; } = 5;

    public float Progress => 1f;

    public bool AtMaxLevel => true;

    public event Action? ProgressChanged;

    public void AwardCheckout(int amountPaid)
    {
    }

    public bool IsUnlocked(string id) => id != lockedId;

    public int? RequiredLevel(string id) => id == lockedId ? 2 : 1;

    public void Raise() => ProgressChanged?.Invoke();
}
