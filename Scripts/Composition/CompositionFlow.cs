using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using CardCleaner.Scripts.Features.Worldgen;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Scripts.Composition;

/// <summary>The parts of the app scope that are engine objects, which the composition root node makes.</summary>
public interface IAppScopeEngine
{
    /// <summary>Frees the node services the last composition made.</summary>
    void FreeOwnedNodes();

    /// <summary>Registers the <see cref="ILog" /> that writes to the Godot output.</summary>
    void RegisterLogging(IServiceContainer container);

    /// <summary>Registers the other engine services and returns the asset paths among them.</summary>
    IAssetPaths RegisterEngineServices(IServiceContainer container);
}

/// <summary>What gets registered in which scope, and when the scene scope is dropped.</summary>
public interface ICompositionFlow
{
    /// <summary>Whether this root composes: only the "Services" autoload does, and any other one logs why not.</summary>
    bool Accepts(bool underTreeRoot, string name);

    void ComposeAppScope();

    /// <summary>
    ///     Registers the services of the scene's providers, then runs the callbacks that waited for them. Providers
    ///     register the same nodes again when called twice, so a repeated pass changes nothing.
    /// </summary>
    void ComposeSceneScope(IEnumerable<object> providers);

    /// <summary>Remembers the scene whose providers the scene scope holds.</summary>
    void SceneArrived(object? scene);

    /// <summary>Drops the scene scope when the removed node is that scene.</summary>
    void NodeRemoved(object node);

    /// <summary>Injects the node if it asks for services.</summary>
    void Inject(object node);
}

/// <summary>Makes the composition flow and runs the service class scan.</summary>
public static class CompositionFlows
{
    // Tests share this assembly; only game classes are scanned for [Service].
    private const string GameNamespace = "CardCleaner.Scripts";

    public static ICompositionFlow Create(ServiceHost host, IAppScopeEngine engine) => new Flow(host, engine);

    /// <summary>Registers the plain [Service] classes of the game lazily, the scan the app scope runs.</summary>
    internal static void RegisterGameServiceClasses(IServiceContainer container) =>
        container.RegisterServiceClasses(
            ServiceClassScan.PlainServiceClassesIn(typeof(CompositionFlows).Assembly, GameNamespace));

    private sealed class Flow(ServiceHost host, IAppScopeEngine engine) : ICompositionFlow
    {
        private object? _scene;

        public bool Accepts(bool underTreeRoot, string name)
        {
            if (underTreeRoot && name == "Services")
                return true;

            ILog.Error($"CompositionRoot {name} is not the Services autoload; it composes nothing");
            return false;
        }

        public void ComposeAppScope()
        {
            engine.FreeOwnedNodes();
            var container = host.Container;
            // First, so the explicit registrations below replace any scanned entry for the same service type.
            RegisterGameServiceClasses(container);
            RegisterCoreServices(container);
            container.SealAppScope();
            host.ExecutePendingCallbacks();
        }

        public void ComposeSceneScope(IEnumerable<object> providers)
        {
            foreach (var node in providers)
                if (node is IServiceProvider provider)
                    provider.RegisterServices(host.Container);
            host.ExecutePendingCallbacks();
        }

        public void SceneArrived(object? scene) => _scene = scene;

        public void NodeRemoved(object node)
        {
            if (!ReferenceEquals(node, _scene))
                return;
            _scene = null;
            host.LeaveScene();
        }

        public void Inject(object node)
        {
            if (node is IDependent dependent)
                dependent.Inject(host);
        }

        private void RegisterCoreServices(IServiceContainer container)
        {
            container.RegisterSingleton(RandomSources.Create());

            engine.RegisterLogging(container);
            // Set before the services below are built: their constructors and _Ready already log through ILog.
            // The sink mirrors the ILog in the host's current container, the same source that Has and Get read.
            ILog.Sink = container.IsRegistered<ILog>() ? container.Resolve<ILog>() : null;

            var assetPaths = engine.RegisterEngineServices(container);

            // The world data is read from files on its first resolve, on the main thread: the workshop in the shop
            // resolves the map pipeline and the tile registry in its _Ready. The main menu and the tests that never
            // build a workshop or a map never load it. The [Service] scan builds TileCatalogData and the terrain
            // phases from these entries.
            container.RegisterLazy<ITileRegistry>(
                () => TileCatalogLoad.Load(assetPaths, container.Resolve<ICompiledAtlasSource>()),
                typeof(ITileMetadataProvider));
            var biomeRegistry = new Lazy<BiomeRegistry>(() =>
            {
                var registry = new BiomeRegistry();
                registry.RegisterDefaultBiomes(assetPaths);
                return registry;
            });
            container.RegisterLazy<IBiomeCatalog>(() => biomeRegistry.Value);
            container.RegisterLazy(() => biomeRegistry.Value.ToBiomeSet());
            var transitionResolver = new Lazy<ITransitionResolver>(() => TransitionResolvers.Create(assetPaths));
            container.RegisterLazy(() => transitionResolver.Value);
            container.RegisterLazy(() => new TransitionPairs(transitionResolver.Value.GetAllTransitionPairs()));

            container.RegisterSingleton<IVisibilityChecker, SimpleVisibilityChecker>();
            container.RegisterSingleton(SafePositionTrackers.Create());
        }
    }
}
