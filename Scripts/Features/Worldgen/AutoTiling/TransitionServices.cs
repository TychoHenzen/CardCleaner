using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.AutoTiling;

/// <summary>Registers the transition resolver the renderers share and the pairs it can draw.</summary>
public static class TransitionServices
{
    public static void Register(IServiceContainer container, IAssetPaths assetPaths)
    {
        var resolver = new Lazy<ITransitionResolver>(() => TransitionResolvers.Create(assetPaths));
        container.RegisterLazy(() => resolver.Value);
        container.RegisterLazy(() => new TransitionPairs(resolver.Value.GetAllTransitionPairs()));
    }
}
