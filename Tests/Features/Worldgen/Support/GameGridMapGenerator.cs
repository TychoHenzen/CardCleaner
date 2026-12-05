using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Features.Worldgen.IrregularMesh;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Features.Worldgen.Support;

/// <summary>The grid map generator over the game's tiles, default biomes and compiled transition pairs.</summary>
internal static class GameGridMapGenerator
{
    internal static IMapGenerator Create() => MapPipeline.GeneratorFor(new GridTerrainPhase(
        TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())),
        MeshMapGeneratorFixture.DefaultBiomes(),
        CompiledTransitionPairs.Load(),
        new WfcMapGenerator.Factory()));
}
