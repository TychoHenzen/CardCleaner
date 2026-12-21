using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Core.Services;

/// <summary>Registers what the player's rescue needs: the visibility check and the safe position tracker.</summary>
public static class SafetyServices
{
    public static void Register(IServiceContainer container)
    {
        container.RegisterSingleton<IVisibilityChecker, SimpleVisibilityChecker>();
        container.RegisterSingleton(SafePositionTrackers.Create());
    }
}
