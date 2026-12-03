using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using NSubstitute;
using IrregularMeshNs = CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

namespace CardCleaner.Tests.Features.Worldgen.Pipeline;

[TestSuite]
public class MapPipelineTest
{
    private const int MeshRings = 20;
    private const ulong Seed = 7UL;

    [TestCase]
    public static async Task PlacementDrawsFromTheSeedAfterTheTerrain()
    {
        var terrain = new FakeTerrainPhase(request => DrawForTerrain(request.Rng));

        var map = await MapPipeline.GeneratorFor(terrain).GenerateAsync(Config());

        var rng = RandomSources.Create(Seed);
        DrawForTerrain(rng);
        var expected = MapPopulation.Place(MeshMapTerrain.Create(CreateMesh()).MapData, rng);
        var data = map.GetMapData();
        AssertThat(data.PlayerStartCell).IsEqual(expected.PlayerStartCell);
        AssertThat(string.Join(",", data.EnemySpawnCells)).IsEqual(string.Join(",", expected.EnemyCells));
    }

    [TestCase]
    public static async Task CompletionIsReportedAfterTheTerrainsProgress()
    {
        var reports = new List<float>();
        var terrain = new FakeTerrainPhase(request => request.Progress?.Report(0.5f));

        await MapPipeline.GeneratorFor(terrain).GenerateAsync(Config(), RecordingProgress(reports));

        AssertThat(string.Join(";", reports)).IsEqual(string.Join(";", 0.5f, 1f));
    }

    [TestCase]
    public static async Task ACancelledTokenThrowsAndBuildsNoTerrain()
    {
        var terrain = new FakeTerrainPhase();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var generation = MapPipeline.GeneratorFor(terrain)
            .GenerateAsync(Config(), cancellationToken: cancellation.Token);

        AssertBool(await EndsAsMapGenerationCancelled(generation)).IsTrue();
        AssertThat(terrain.Builds).IsEqual(0);
    }

    [TestCase]
    public static async Task ATerrainCancellationSurfacesAsMapGenerationCancelled()
    {
        var terrain = new FakeTerrainPhase(_ => throw new OperationCanceledException());

        var generation = MapPipeline.GeneratorFor(terrain).GenerateAsync(Config());

        AssertBool(await EndsAsMapGenerationCancelled(generation)).IsTrue();
        AssertThat(terrain.Builds).IsEqual(1);
    }

    [TestCase]
    public static async Task ACancelDuringTheTerrainBuildThrowsAndReportsNoCompletion()
    {
        var reports = new List<float>();
        using var cancellation = new CancellationTokenSource();
        // Like the irregular terrain phase, this one never reads its token and returns a finished terrain.
        var terrain = new FakeTerrainPhase(_ => cancellation.Cancel());

        var generation = MapPipeline.GeneratorFor(terrain)
            .GenerateAsync(Config(), RecordingProgress(reports), cancellation.Token);

        AssertBool(await EndsAsMapGenerationCancelled(generation)).IsTrue();
        AssertThat(terrain.Builds).IsEqual(1);
        AssertThat(reports.Count).IsEqual(0);
    }

    [TestCase]
    public static void TheTerrainBuildsOffTheCallingThread()
    {
        var terrain = new FakeTerrainPhase();
        var callingThread = Environment.CurrentManagedThreadId;

        // Blocking keeps the calling thread busy, so the build cannot be queued back onto it.
        MapPipeline.GeneratorFor(terrain).GenerateAsync(Config()).GetAwaiter().GetResult();

        AssertThat(terrain.Builds).IsEqual(1);
        AssertThat(terrain.BuildThread).IsNotEqual(callingThread);
    }

    private static MapGenerationConfig Config() => new() { Seed = Seed };

    private static IProgress<float> RecordingProgress(List<float> reports)
    {
        var progress = Substitute.For<IProgress<float>>();
        progress.When(p => p.Report(Arg.Any<float>())).Do(call => reports.Add(call.Arg<float>()));
        return progress;
    }

    private static void DrawForTerrain(IRandom rng)
    {
        for (var draw = 0; draw < 5; draw++)
            rng.RandiRange(0, 100);
    }

    private static async Task<bool> EndsAsMapGenerationCancelled(Task<IGeneratedMap> generation)
    {
        try
        {
            await generation;
            return false;
        }
        catch (MapGenerationCancelledException)
        {
            return true;
        }
    }

    private static IrregularMeshNs.IrregularMesh CreateMesh()
    {
        var mesh = IrregularMeshNs.MeshGenerator.Generate(new IrregularMeshNs.MeshGenerator.GenerationConfig
        {
            Rings = MeshRings,
            Seed = 11,
            RelaxationIterations = 0
        });
        foreach (var vertex in mesh.Vertices)
            vertex.TerrainType = 1;
        mesh.UpdateAllCachedProperties();
        return mesh;
    }

    private sealed class FakeTerrainPhase(Action<MapTerrainRequest>? onBuild = null) : IMapTerrainPhase
    {
        public int Builds { get; private set; }

        public int BuildThread { get; private set; }

        public IMapTerrain Build(MapTerrainRequest request, CancellationToken cancellationToken)
        {
            Builds++;
            BuildThread = Environment.CurrentManagedThreadId;
            onBuild?.Invoke(request);
            return MeshMapTerrain.Create(CreateMesh());
        }
    }
}
