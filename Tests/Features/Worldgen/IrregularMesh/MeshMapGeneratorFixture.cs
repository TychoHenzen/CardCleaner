using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Tests.TestUtilities;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.IrregularMesh;

/// <summary>
/// Shared inputs for the irregular map tests: the terrain phase over fresh registries, its generator and one that
/// never finishes, the default biomes and cards, and what an irregular map screen resolves and waits for.
/// </summary>
public static class MeshMapGeneratorFixture
{
    /// <summary>Names a map wait; the map builds on the thread pool, so waits are bounded in time.</summary>
    public const string MapShows = "the irregular map to show";

    public static IrregularMeshNs.MeshTerrainPhase TerrainPhase(int rings) =>
        new(
            TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())),
            DefaultBiomes(),
            TestUtilities.CompiledTransitionPairs.Load(),
            new WfcMapGenerator.Factory(),
            rings);

    /// <summary>The irregular map's generator over a terrain phase of that many rings.</summary>
    public static IMapGenerator Create(int rings) => MapPipeline.GeneratorFor(TerrainPhase(rings));

    /// <summary>A generator whose maps never arrive, for tests that need a generation still running.</summary>
    public static IMapGenerator Pending() => new PendingMapGenerator();

    /// <summary>A pipeline whose irregular generator has that many rings; its grid maps never arrive.</summary>
    public static IMapPipeline Pipeline(int rings) => new TestMapPipeline(Pending(), Create(rings));

    /// <summary>
    /// Empties the test services, registers what an irregular map screen resolves (the transition resolver it draws
    /// with and a game session), adds the session to the tree and returns it.
    /// </summary>
    public static GameSessionService AddScreenSession()
    {
        TestServices.Reset();
        TestServices.Container.RegisterSingleton<ITransitionResolver>(GameTransitionResolver.Shared);
        var session = TestServices.CreateGameSession();
        TestServices.Container.RegisterSingleton<IGameSessionService>(session);
        AddNode(session);
        return session;
    }

    public static BiomeSet DefaultBiomes()
    {
        var biomes = new BiomeRegistry();
        biomes.RegisterDefaultBiomes(new GodotAssetPaths());
        return biomes.ToBiomeSet();
    }

    public static CardSignature[] TerrainCards() => new[]
    {
        new CardSignature(new[] { 1f, 1f, 0f, -1f, 0f, 0.5f, 0f, 0f }),
        new CardSignature(new[] { -1f, -1f, 1f, 1f, 0f, -0.5f, 0f, 0f })
    };

    public static string TerrainOf(IrregularMeshNs.IIrregularMesh mesh) =>
        string.Join(",", mesh.Vertices.Select(v => $"{v.TerrainType}:{v.TileId}:{v.ForegroundTileId}:{v.Position}"));

    private sealed class PendingMapGenerator : IMapGenerator
    {
        public Task<IGeneratedMap> GenerateAsync(
            MapGenerationConfig config,
            IProgress<float>? progress = null,
            CancellationToken cancellationToken = default) =>
            new TaskCompletionSource<IGeneratedMap>().Task;
    }
}
