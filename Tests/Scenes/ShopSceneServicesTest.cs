using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CardCleaner.Scripts.Composition;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The shared shop setup (<see cref="ShopSceneServices.Instantiate()" />) does not depend on what ran before it:
///     the shop resolves the same services and logs no missing one after a suite that left the container empty and
///     after one that composed it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public partial class ShopSceneServicesTest
{
    private const int SettleFrames = 4;

    private sealed class Leftover;

    private sealed record ShopRun(List<string> Services, List<string> MissingServiceLines);

    [GeneratedRegex(@"service \w+ not registered", RegexOptions.IgnoreCase)]
    private static partial Regex MissingService();

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public static async Task TheShopResolvesAndLogsTheSameAfterAResetAsAfterAReinitialize()
    {
        TestServices.Reset();
        var afterReset = await BuildShop();

        TestServices.Reinitialize();
        var afterReinitialize = await BuildShop();

        AssertThat(afterReset.Services).Contains(
            "ICardSpawner: the shop's World/Cards", "IGameSettings: the shop's Services/GameSettings",
            "IMoneyService: the shop's money model", "IOrderingService: the shop's Services/OrderingService");
        AssertThat(string.Join("\n", afterReinitialize.Services)).IsEqual(string.Join("\n", afterReset.Services));
        AssertThat(string.Join("\n", afterReset.MissingServiceLines)).IsEqual("");
        AssertThat(string.Join("\n", afterReinitialize.MissingServiceLines)).IsEqual("");
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public static void EachLayoutSuiteInheritsOneInstanceHookThatEmptiesTheContainer()
    {
        foreach (var suite in new[] { typeof(ShopSceneContractTest), typeof(ShopSceneLayoutWalkTest) })
        {
            var hooks = suite.GetMethods(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(method => method.GetCustomAttribute<AfterTestAttribute>() is not null).ToList();
            AssertThat(string.Join(", ", hooks.Select(hook => $"{hook.DeclaringType!.Name}.{hook.Name}")))
                .IsEqual("ShopSceneContractTestBase.Teardown");
            AssertBool(hooks[0].IsStatic).IsFalse();

            TestServices.Container.RegisterSingleton(new Leftover());
            hooks[0].Invoke(Activator.CreateInstance(suite), null);
            AssertBool(TestServices.Container.IsRegistered<Leftover>()).IsFalse();
        }
    }

    // Builds the shop through the shared setup, lets it ready and settle, reads what it resolves and frees it, so the
    // next composition finds none of its provider nodes. A missing service shows in the engine log (an exception in a
    // callback of the engine) or in the game's log (one a queued service callback threw).
    private static async Task<ShopRun> BuildShop()
    {
        using var engineLog = EngineErrorLog.Capture();
        var shop = ShopSceneServices.Instantiate();
        var gameLog = Substitute.For<ILog>();
        ILog.Sink = gameLog;
        List<string> services;
        try
        {
            ((SceneTree)Engine.GetMainLoop()).Root.AddChild(shop);
            await BoundedWait.SyncPhysicsFrames(SettleFrames);
            services = Resolved(shop);
        }
        finally
        {
            shop.Free();
            ILog.Sink = null;
        }

        var logged = gameLog.ReceivedCalls()
            .Select(call => string.Join(" ", call.GetArguments()));
        var missing = engineLog.Matching("not registered").Concat(logged)
            .Where(line => MissingService().IsMatch(line)).ToList();
        return new ShopRun(services, missing);
    }

    // Every type of the game the container answers for, and what answers: one of this shop's own objects, or the type
    // of any other object.
    private static List<string> Resolved(Node shop)
    {
        var money = shop.GetNode<MoneyService>("Services/MoneyService").Model;
        return typeof(CompositionRoot).Assembly.GetTypes()
            .Where(type => !type.ContainsGenericParameters && TestServices.Container.IsRegistered(type))
            .Select(type => $"{type.Name}: {Describe(shop, money, TestServices.Container.Resolve(type))}")
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static string Describe(Node shop, object money, object service)
    {
        if (service is Node node && shop.IsAncestorOf(node))
            return $"the shop's {shop.GetPathTo(node)}";

        return ReferenceEquals(service, money) ? "the shop's money model" : service.GetType().Name;
    }
}
