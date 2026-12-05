using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Automation;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Scripts.Features.Shop.Screens;
using CardCleaner.Tests.Scenes;
using CardCleaner.Tests.TestUtilities;
using Godot;
using IServiceProvider = CardCleaner.Scripts.Core.Interfaces.IServiceProvider;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>
///     Shared harness of the automation suites: the shop scene composed the way the game composes it (as
///     ShopWorkshopMapSessionSceneTest does), with the automation commands on it. The player's mouse look and movement
///     need the core InputService and every scene provider, which a hand-registered rig leaves out.
/// </summary>
public sealed class AutomationShopRig : IDisposable
{
    // Just under the walking speed of 5 m/s, so only an unobstructed player counts.
    private const float FullSpeed = 4.9f;

    private static readonly Vector2I RootWindowSize = new(1280, 720);

    private readonly Node? _previousScene;
    private readonly Vector2I _originalRootSize;
    private readonly List<Node> _coreServiceNodes = new();

    public AutomationShopRig()
    {
        _previousScene = Tree.CurrentScene;
        _originalRootSize = Tree.Root.Size;
        Tree.Root.Size = RootWindowSize;

        TestServices.Reinitialize();
        _coreServiceNodes.Add((Node)TestServices.Resolver.Get<IInputService>());
        _coreServiceNodes.Add((Node)TestServices.Resolver.Get<IPlayerResetService>());

        Shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        Tree.Root.AddChild(Shop);
        Tree.CurrentScene = Shop;
        foreach (var node in Tree.GetNodesInGroup("service_providers"))
        {
            if (node is IServiceProvider provider)
                provider.RegisterServices(TestServices.Container);
        }

        TestServices.ExecutePendingCallbacks();
        Player = Shop.GetNode<PlayerController>("Player");
        Commands = new AutomationCommands(Shop);
    }

    public SceneTree Tree { get; } = (SceneTree)Engine.GetMainLoop();
    public Node3D Shop { get; }
    public PlayerController Player { get; }
    public AutomationCommands Commands { get; }
    public ScreenTerminal PcTerminal => Shop.GetNode<ScreenTerminal>("World/Markers/PcLocation/PcTerminal");

    public async Task<JsonNode> Run(string command, JsonObject args)
    {
        var line = new JsonObject { ["id"] = 1, ["cmd"] = command, ["args"] = args }.ToJsonString();
        return JsonNode.Parse(await Commands.Execute(AutomationProtocol.Parse(line)))!;
    }

    /// <summary>
    ///     Runs a walking command and calls <paramref name="act" /> once, in the first process frame that finds the
    ///     player at full speed and a metre from the start, before the walker looks at the player in that frame.
    /// </summary>
    public async Task<JsonNode> RunActingPartway(string command, JsonObject args, Action act)
    {
        var start = Player.GlobalPosition;
        var acted = false;

        void ActOnce()
        {
            var speed = new Vector2(Player.Velocity.X, Player.Velocity.Z).Length();
            if (acted || speed < FullSpeed || Player.GlobalPosition.DistanceTo(start) < 1f)
                return;
            acted = true;
            act();
        }

        Tree.ProcessFrame += ActOnce;
        try
        {
            return await Run(command, args);
        }
        finally
        {
            Tree.ProcessFrame -= ActOnce;
        }
    }

    public static void AssertOk(JsonNode reply) =>
        AssertBool(reply["ok"]!.GetValue<bool>()).OverrideFailureMessage(reply.ToJsonString()).IsTrue();

    public void Dispose()
    {
        Input.ParseInputEvent(new InputEventAction { Action = PathWalker.ForwardAction, Pressed = false });
        TestServices.Reset();
        Tree.CurrentScene = _previousScene;
        Tree.Root.RemoveChild(Shop);
        Shop.Free();
        foreach (var node in _coreServiceNodes.Where(GodotObject.IsInstanceValid))
            node.QueueFree();
        _coreServiceNodes.Clear();
        Tree.Root.Size = _originalRootSize;
    }
}
