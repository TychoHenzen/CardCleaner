using System;
using CardCleaner.Scripts.Core.Interfaces;

namespace CardCleaner.Scripts.Features.Worldgen.Biomes;

/// <summary>Registers the biome catalog and set, both read from the biome files on their first resolve.</summary>
public static class BiomeServices
{
    public static void Register(IServiceContainer container, IAssetPaths assetPaths)
    {
        var registry = new Lazy<BiomeRegistry>(() =>
        {
            var biomes = new BiomeRegistry();
            biomes.RegisterDefaultBiomes(assetPaths);
            return biomes;
        });
        container.RegisterLazy<IBiomeCatalog>(() => registry.Value);
        container.RegisterLazy(() => registry.Value.ToBiomeSet());
    }
}
