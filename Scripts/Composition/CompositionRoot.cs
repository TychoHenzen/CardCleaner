using System.Collections.Generic;
using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Player.Services;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using Godot;

namespace CardCleaner.Scripts.Composition;

/// <summary>
///     Composes the service container as the "Services" autoload and injects every IDependent node that enters
///     the tree. Any other instance logs an error and composes nothing. Owns one <see cref="ServiceHost" />.
///     The container has two scopes. The app scope (the [Service] scan and the core services) is composed once,
///     synchronously in _Ready, so the first scene's nodes can resolve it in their own _Ready. The scene scope (the
///     current scene's service providers) is registered after each scene is ready and dropped when it leaves.
///     What goes into which scope is in <see cref="CompositionFlows" />; this node connects it to the tree.
/// </summary>
public partial class CompositionRoot : Node, IAppScopeEngine
{
    // Node services the last Compose added as children; the next Compose frees them before it builds new ones.
    private readonly List<Node> _ownedNodes = new();

    private ICompositionFlow? _flow;

    // Only the autoload subscribes to the tree's signals; _ExitTree must not disconnect handlers it never connected.
    private bool _injecting;

    /// <summary>The container, pending callbacks and resolver of this root; tests read the autoload's.</summary>
    internal ServiceHost Host { get; } = new();

    // The core and feature services that this root composes beside the scanned ones and the engine's.
    private ICompositionFlow Flow => _flow ??= CompositionFlows.Create(Host, this,
        (container, _) => RandomServices.Register(container), (container, _) => SafetyServices.Register(container),
        TileServices.Register, BiomeServices.Register, TransitionServices.Register);

    public override void _Ready()
    {
        if (!Flow.Accepts(GetParent() == GetTree().Root, Name.ToString()))
            return;

        var tree = GetTree();
        // Subscribed first: ComposeAppScope adds IDependent node services that must be injected as they enter.
        tree.NodeAdded += OnNodeAdded;
        tree.NodeRemoved += OnNodeRemoved;
        tree.SceneChanged += OnSceneChanged;
        _injecting = true;
        InjectExistingNodes();
        ComposeOnStartup();
    }

    public override void _ExitTree()
    {
        if (!_injecting)
            return;
        var tree = GetTree();
        tree.NodeAdded -= OnNodeAdded;
        tree.NodeRemoved -= OnNodeRemoved;
        tree.SceneChanged -= OnSceneChanged;
        _injecting = false;
    }

    // The app scope now, before the main scene's _Ready; the scene scope after it. The main scene is in the tree
    // but not ready yet, and its providers join their group in their own _Ready.
    internal void ComposeOnStartup()
    {
        ComposeAppScope();
        Flow.SceneArrived(GetTree().CurrentScene);
        CallDeferred(MethodName.ComposeSceneScope);
    }

    // Injects once every IDependent node that entered the tree before the autoload subscribed to NodeAdded. The
    // main scene has entered the tree when Services gets _Ready, so the pass injects its nodes before their _Ready.
    // They can resolve app-scope services directly; a scene-scope service needs Get<T>(callback), like any scene's.
    internal void InjectExistingNodes() => InjectSubtree(GetTree().Root);

    // Internal so that TestServices can compose both scopes again on the autoload synchronously.
    internal void Compose()
    {
        ComposeAppScope();
        ComposeSceneScope();
    }

    internal void ComposeAppScope() => Flow.ComposeAppScope();

    internal void ComposeSceneScope() => Flow.ComposeSceneScope(GetTree().GetNodesInGroup("service_providers"));

    // A test may already have freed or queued these nodes itself, so only live, unqueued ones are freed here.
    void IAppScopeEngine.FreeOwnedNodes()
    {
        foreach (var node in _ownedNodes)
            if (IsInstanceValid(node) && !node.IsQueuedForDeletion())
                node.QueueFree();
        _ownedNodes.Clear();
    }

    void IAppScopeEngine.RegisterLogging(IServiceContainer container) =>
        container.RegisterSingleton<ILog, LoggingService>();

    IAssetPaths IAppScopeEngine.RegisterEngineServices(IServiceContainer container)
    {
        var inputService = new InputService();
        AddOwnedChild(inputService);
        container.RegisterSingleton<IInputService>(inputService);

        var assetPaths = new GodotAssetPaths();
        container.RegisterSingleton<IAssetPaths>(assetPaths);

        var playerResetService = new PlayerResetService();
        AddOwnedChild(playerResetService);
        container.RegisterSingleton<IPlayerResetService>(playerResetService);
        return assetPaths;
    }

    // SceneTree emits node_added after the node's _EnterTree and before its children enter and before its _Ready,
    // which is the timing the IDependent contract promises.
    private void OnNodeAdded(Node node) => Flow.Inject(node);

    // ChangeSceneToFile removes the outgoing scene at once and adds the new one at the end of the frame, so the
    // scope is always dropped before the next scene's nodes enter and queue callbacks.
    private void OnNodeRemoved(Node node) => Flow.NodeRemoved(node);

    // Emitted once the new scene is in the tree and every node in it, providers included, has run _Ready.
    private void OnSceneChanged()
    {
        Flow.SceneArrived(GetTree().CurrentScene);
        ComposeSceneScope();
    }

    private void InjectSubtree(Node node)
    {
        OnNodeAdded(node);
        foreach (var child in node.GetChildren())
            InjectSubtree(child);
    }

    private void AddOwnedChild(Node node)
    {
        AddChild(node);
        _ownedNodes.Add(node);
    }
}
