using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using Godot;

namespace CardCleaner.Tests.TestUtilities;

/// <summary>
/// The grid map pipeline of one seed and two fixed cards, built from one RNG as GridTerrainPhase and the shared
/// placement build it, over the tile data the game ships. WfcGridFingerprintTest and WorldMapTerrainRendererPinTest
/// pin the map it makes.
/// </summary>
internal sealed class SeededGridPipeline
{
    internal const ulong Seed = 4242;
    internal static readonly Vector2I Size = new(16, 12);

    private SeededGridPipeline(
        TileRegistry tiles, BiomeRegistry biomes, IRandom rng, GridMapGenerationPipeline generator)
    {
        Tiles = tiles;
        Biomes = biomes;
        Rng = rng;
        Generator = generator;
    }

    internal TileRegistry Tiles { get; }

    internal BiomeRegistry Biomes { get; }

    internal IRandom Rng { get; }

    internal GridMapGenerationPipeline Generator { get; }

    internal static SeededGridPipeline Build()
    {
        var tiles = TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource());
        var biomes = new BiomeRegistry();
        biomes.RegisterDefaultBiomes(new GodotAssetPaths());
        var rng = RandomSources.Create(Seed);
        var gradient = Gradients.FromCards(MapCards(), rng);
        var biomeProvider = BiomeMaps.Create(biomes.ToBiomeSet(), gradient.GetSignatureAt, Size);
        var transitionPairs = GameTransitionResolver.Shared.GetAllTransitionPairs().ToList();
        var catalog = TileCatalogData.From(tiles);
        var wfcGenerator = new WfcMapGenerator(new WfcAdjacencyRules(transitionPairs), catalog);
        var generator = GridTerrainPhase.CreatePipeline(
            rng, biomeProvider, catalog, wfcGenerator, biomes.ToBiomeSet(), gradient);
        return new SeededGridPipeline(tiles, biomes, rng, generator);
    }

    private static CardSignature[] MapCards() => new[]
    {
        new CardSignature(new[] { 1f, 1f, 0f, -1f, 0f, 0.5f, 0f, 0f }),
        new CardSignature(new[] { -1f, -1f, 1f, 1f, 0f, -0.5f, 0f, 0f })
    };
}
