using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Scripts.Composition;

/// <summary>Makes the composition flow and runs the service class scan.</summary>
public static class CompositionFlows
{
    // Tests share this assembly; only game classes are scanned for [Service].
    private const string GameNamespace = "CardCleaner.Scripts";

    /// <summary>A flow whose app scope also gets the services that <paramref name="services" /> add.</summary>
    public static ICompositionFlow Create(
        IServiceHost host, IAppScopeEngine engine, params Action<IServiceContainer, IAssetPaths>[] services) =>
        new Flow(host, engine, services);

    /// <summary>Registers the plain [Service] classes of the game lazily, the scan the app scope runs.</summary>
    internal static void RegisterGameServiceClasses(IServiceContainer container) =>
        container.RegisterServiceClasses(
            ServiceClassScan.PlainServiceClassesIn(typeof(CompositionFlows).Assembly, GameNamespace));

    private sealed class Flow(
        IServiceHost host, IAppScopeEngine engine, Action<IServiceContainer, IAssetPaths>[] services)
        : ICompositionFlow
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
            engine.RegisterLogging(container);
            // Set before the services below are built: their constructors and _Ready already log through ILog.
            // The sink mirrors the ILog in the host's current container, the same source that Has and Get read.
            ILog.Sink = container.IsRegistered<ILog>() ? container.Resolve<ILog>() : null;

            var assetPaths = engine.RegisterEngineServices(container);

            foreach (var register in services)
                register(container, assetPaths);
        }
    }
}
