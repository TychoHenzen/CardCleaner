using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Controllers;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;
using Saveable;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Drives the production player of the shop scene through PlayerController's own movement loop
/// (input actions, MoveAndSlide, gravity) from the spawn through all three areas and back, and through the actions
/// the player registers with the input service: mouse look, the light keys and the reset key.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopScenePlayerWalkTest
{
    private const float FallLimitY = -1f;

    private Node3D _shop = null!;
    private CharacterBody3D _player = null!;
    private IInputService _input = null!;
    private IPlayerResetService _resetService = null!;
    private readonly Dictionary<string, Action> _actions = new();

    [BeforeTest]
    public async Task Setup()
    {
        _shop = GD.Load<PackedScene>(ShopSceneProbe.ScenePath).Instantiate<Node3D>();
        _player = _shop.GetNode<CharacterBody3D>("Player");

        // The test scene is not the current scene, so hand the scene-owned settings to the player directly.
        TestServices.Reset();
        TestServices.Container.RegisterSingleton<IGameSettings>(_shop.GetNode<GameSettings>("Services/GameSettings"));
        _actions.Clear();
        _input = Substitute.For<IInputService>();
        _input.When(input => input.RegisterAction(Arg.Any<object>(), Arg.Any<string>(), Arg.Any<Key>(),
            Arg.Any<Action>())).Do(call => _actions[call.ArgAt<string>(1)] = call.ArgAt<Action>(3));
        TestServices.Container.RegisterSingleton(_input);
        _resetService = Substitute.For<IPlayerResetService>();
        TestServices.Container.RegisterSingleton(_resetService);

        AddNode(_shop);
        await ISceneRunner.SyncPhysicsFrame;
        await ISceneRunner.SyncPhysicsFrame;
    }

    [AfterTest]
    public static void ReleaseInput()
    {
        Input.ActionRelease("ui_up");
        TestServices.Reset();
    }

    [TestCase]
    public async Task PlayerSettlesOnTheFloorAtSpawn()
    {
        await BoundedWait.SyncPhysicsFrames(30);

        AssertBool(_player.IsOnFloor()).IsTrue();
        AssertBool(_player.GlobalPosition.Y > FallLimitY).IsTrue();
    }

    [TestCase]
    public void TheMouseAndTheKeysTurnTheHeadRunTheLightAndAskForAReset()
    {
        var player = (PlayerController)_player;
        var settings = _shop.GetNode<GameSettings>("Services/GameSettings");
        var head = _player.GetNode<Node3D>("Head");
        var light = _player.GetNode<SpotLight3D>("Head/Camera3D/SpotLight3D");
        settings.InvertY = false;
        settings.CurrentLightMode = LightMode.Off;
        settings.LightIntensity = 1f;

        _input.MouseMoved += Raise.Event<Action<Vector2>>(new Vector2(0f, -10f));
        AssertFloat(head.RotationDegrees.X).IsGreater(0f);

        _actions["cycle_light"]();
        _actions["increase_light_intensity"]();
        AssertBool(light.Visible).IsTrue();
        AssertThat(light.LightColor).IsEqual(new Color(0.4f, 0.2f, 1f));
        AssertFloat(light.LightEnergy).IsEqualApprox(1.2f, 0.001f);
        AssertFloat(light.SpotRange).IsEqualApprox(8f, 0.001f);

        _actions["player_reset"]();
        _resetService.Received(1).ResetPlayerToSafety();

        player.ControlEnabled = false;
        _actions["cycle_light"]();
        AssertThat(settings.CurrentLightMode).IsEqual(LightMode.Blacklight);
    }

    [TestCase]
    public void AResetReachesThePlayerModelAndTheLookPitchSurvivesASaveAndLoad()
    {
        var player = (PlayerController)_player;

        _input.MouseMoved += Raise.Event<Action<Vector2>>(new Vector2(0f, -10f));
        var pitch = player.Model.PitchDegrees;
        AssertFloat(pitch).IsGreater(0f);
        var save = new NodeSave();
        player.Save(save);
        _input.MouseMoved += Raise.Event<Action<Vector2>>(new Vector2(0f, 30f));
        AssertFloat(player.Model.PitchDegrees).IsLess(pitch);
        player.Load(save);
        AssertFloat(player.Model.PitchDegrees).IsEqualApprox(pitch, 0.001f);

        AssertThat(player.ResetCount).IsEqual(0);
        player.ResetToPosition(player.GlobalPosition);
        AssertThat(player.ResetCount).IsEqual(1);
    }

    [TestCase]
    public async Task PlayerWalksStorefrontStorageBackofficeAndBack()
    {
        using var clock = FastClock.Start();
        var route = ShopSceneProbe.StorefrontToStorage
            .Skip(1)
            .Concat(ShopSceneProbe.StorageToBackoffice.Skip(1))
            .Concat(ShopSceneProbe.BackofficeToStorefront.Skip(1));

        foreach (var waypoint in route)
        {
            var walk = await PlayerWalker.WalkTo(_player, waypoint);

            AssertBool(walk.Arrived).IsTrue();
            AssertBool(_player.GlobalPosition.Y > FallLimitY).IsTrue();
        }

        AssertBool(_player.IsOnFloor()).IsTrue();
    }

    [TestCase]
    public async Task PlayerWalksInThroughTheRoadDoor()
    {
        using var clock = FastClock.Start();
        var route = new[]
        {
            new Vector2(6.05f, 11.5f), new Vector2(6.05f, 14.5f), new Vector2(18.05f, 14.5f),
            new Vector2(18.05f, 10f), new Vector2(20f, 9f),
        };

        foreach (var waypoint in route)
        {
            var walk = await PlayerWalker.WalkTo(_player, waypoint);

            AssertBool(walk.Arrived).IsTrue();
            AssertBool(_player.GlobalPosition.Y > FallLimitY).IsTrue();
        }

        AssertBool(_player.IsOnFloor()).IsTrue();
    }
}
