using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Randomness;
using CardCleaner.Scripts.Features.Card.Services;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.Ordering;
using CardCleaner.Scripts.Features.Shop.Progression;
using CardCleaner.Tests.TestUtilities;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Hands the services an instantiated shop scene owns to the test container, because a test scene is not the
/// current scene and the composition root does not pick them up.
/// </summary>
public static class ShopSceneServices
{
    private const ulong SharedSeed = 556;

    /// <summary>
    /// The shared setup of the suites that have no services of their own to hand over: instantiates the shop with an
    /// emptied container that then holds the services this instance owns, so what the shop resolves and logs does not
    /// depend on the suite that ran before. Call <see cref="TestServices.Reset" /> after the test.
    /// </summary>
    public static Node3D Instantiate() => (Node3D)Instantiate(GD.Load<PackedScene>(ShopSceneProbe.ScenePath));

    /// <summary>
    /// <see cref="Instantiate()" /> for a suite that keeps the packed scene or walks every shipped scene. Any other
    /// scene gets the emptied container alone, so none sees the services of a shop that was freed before it.
    /// </summary>
    public static Node Instantiate(
        PackedScene scene, PackedScene.GenEditState editState = PackedScene.GenEditState.Disabled)
    {
        var instance = scene.Instantiate(editState);
        if (scene.ResourcePath == ShopSceneProbe.ScenePath)
            RegisterWithCardSpawner((Node3D)instance, SharedSeed);
        else
            TestServices.Reset();
        return instance;
    }

    public static void Register(Node3D shop, ulong seed)
    {
        TestServices.Reset();
        TestServices.Container.RegisterSingleton<IGameSettings>(shop.GetNode<GameSettings>("Services/GameSettings"));
        TestServices.Container.RegisterSingleton<IMoneyService>(
            shop.GetNode<MoneyService>("Services/MoneyService").Model);
        TestServices.Container.RegisterSingleton<IShopProgression>(
            shop.GetNode<ShopProgression>("Services/ShopProgression"));
        TestServices.Container.RegisterSingleton<IOrderingService>(
            shop.GetNode<OrderingService>("Services/OrderingService"));
        TestServices.Container.RegisterSingleton(RandomSources.Create(seed));
        TestServices.Container.RegisterSingleton(Substitute.For<ICardGenerator>());
        TestServices.Container.RegisterSingleton<ICardSpawningService>(
            shop.GetNode<CardSpawningService>("Services/SpawningService"));
    }

    public static void RegisterWithCardSpawner(Node3D shop, ulong seed)
    {
        Register(shop, seed);
        TestServices.Container.RegisterSingleton<ICardSpawner>((ICardSpawner)shop.GetNode("World/Cards"));
    }
}
