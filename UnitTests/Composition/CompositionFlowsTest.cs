using CardCleaner.Scripts.Composition;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Tests.Features.Worldgen.Biomes;
using CardCleaner.Tests.TestUtilities;
using NSubstitute;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Tests.Composition;

/// <summary>What the composition registers in which scope, and when it drops the scene scope.</summary>
[TestSuite]
public class CompositionFlowsTest
{
    private ILog? _previousSink;
    private RecordingLog _log = null!;
    private FakeEngine _engine = null!;
    private ServiceHost _host = null!;
    private ICompositionFlow _flow = null!;

    [BeforeTest]
    public void Setup()
    {
        _previousSink = ILog.Sink;
        _log = new RecordingLog();
        ILog.Sink = _log;
        _engine = new FakeEngine(_log);
        _host = new ServiceHost();
        _flow = CompositionFlows.Create(_host, _engine,
            (container, _) => RandomServices.Register(container), (container, _) => SafetyServices.Register(container),
            TileServices.Register, BiomeServices.Register, TransitionServices.Register);
    }

    [AfterTest]
    public void Teardown() => ILog.Sink = _previousSink;

    [TestCase]
    public void OnlyTheAutoloadComposes()
    {
        AssertBool(_flow.Accepts(true, "Services")).IsTrue();
        AssertBool(_flow.Accepts(false, "Services")).IsFalse();
        AssertBool(_flow.Accepts(true, "Other")).IsFalse();

        AssertThat(string.Join("|", _log.Errors)).IsEqual(
            "CompositionRoot Services is not the Services autoload; it composes nothing|"
            + "CompositionRoot Other is not the Services autoload; it composes nothing");
    }

    [TestCase]
    public void TheAppScopeBuildsTheMapPipelineAndItsTerrainPhasesOnce()
    {
        _flow.ComposeAppScope();

        AssertThat(_host.Get<IMapPipeline>()).IsInstanceOf<MapPipeline>();
        AssertThat(_host.Get<IMeshTerrainPhase>()).IsInstanceOf<MeshTerrainPhase>();
        AssertThat(_host.Get<IGridTerrainPhase>()).IsInstanceOf<GridTerrainPhase>();
        AssertThat(_host.Get<IMapPipeline>()).IsSame(_host.Get<IMapPipeline>());
        AssertThat(_host.Get<IMeshTerrainPhase>()).IsSame(_host.Get<IMeshTerrainPhase>());
        AssertThat(_host.Get<IGridTerrainPhase>()).IsSame(_host.Get<IGridTerrainPhase>());
    }

    [TestCase]
    public void ComposingFreesTheOldNodesAndSetsTheLogSinkAndRunsWaitingCallbacks()
    {
        var waited = 0;
        _host.Get<IAssetPaths>(_ => waited++);
        ILog.Sink = null;

        _flow.ComposeAppScope();

        AssertThat(_engine.Freed).IsEqual(1);
        AssertThat(ILog.Sink).IsSame(_log);
        AssertThat(waited).IsEqual(1);
    }

    [TestCase]
    public void TheSceneScopeHoldsTheProvidersUntilItsSceneLeaves()
    {
        var scene = new object();
        _flow.ComposeAppScope();
        _flow.SceneArrived(scene);
        var provider = Substitute.For<IServiceProvider>();
        provider.When(p => p.RegisterServices(Arg.Any<IServiceContainer>()))
            .Do(call => call.Arg<IServiceContainer>().RegisterSingleton(new SceneThing()));

        _flow.ComposeSceneScope(new[] { new object(), provider });
        _flow.NodeRemoved(new object());
        AssertBool(_host.Has<SceneThing>()).IsTrue();
        _flow.NodeRemoved(scene);

        AssertBool(_host.Has<SceneThing>()).IsFalse();
        AssertBool(_host.Has<IAssetPaths>()).IsTrue();
    }

    [TestCase]
    public void OnlyADependentNodeIsInjected()
    {
        var dependent = Substitute.For<IDependent>();

        _flow.Inject(new object());
        _flow.Inject(dependent);

        dependent.Received(1).Inject(_host);
    }

    private sealed class SceneThing;

    // Registers what the node makes, with plain stand-ins for the engine objects.
    private sealed class FakeEngine(ILog log) : IAppScopeEngine
    {
        public int Freed { get; private set; }

        public void FreeOwnedNodes() => Freed++;

        public void RegisterLogging(IServiceContainer container) => container.RegisterSingleton(log);

        public IAssetPaths RegisterEngineServices(IServiceContainer container)
        {
            container.RegisterSingleton(Substitute.For<IInputService>());
            container.RegisterSingleton(Substitute.For<IPlayerResetService>());
            container.RegisterSingleton<ICompiledAtlasSource>(new NoCompiledAtlas());
            container.RegisterSingleton(ShippedTileData.Paths);
            return ShippedTileData.Paths;
        }
    }

    // The compiled atlas is an engine resource; without it the catalog reads the tile data files.
    private sealed class NoCompiledAtlas : ICompiledAtlasSource
    {
        public bool IsAvailable(string? mappingPath) => false;

        public AtlasMapping.AtlasMappingData? LoadMapping(string? mappingPath) => null;

        public bool CanBuild(string? mappingPath) => false;
    }
}
