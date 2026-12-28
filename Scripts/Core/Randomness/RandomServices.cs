using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Core.Randomness;

/// <summary>Registers the app scope's random number source.</summary>
public static class RandomServices
{
    public static void Register(IServiceContainer container) =>
        container.RegisterSingleton(RandomSources.Create());
}
