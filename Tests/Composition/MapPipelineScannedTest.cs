using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Composition;

/// <summary>
/// The map pipeline and what it is built from are [Service] classes the composition root's scan builds; the root no
/// longer news them up.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class MapPipelineScannedTest
{
    [AfterTest]
    public static void TearDown()
    {
        TestServices.Reset();
    }

    [TestCase]
    public static void ComposedRootResolvesTheMapPipelineAndItsParts()
    {
        // Arrange and act - the autoload composes; the scan builds each class from the registered data
        TestServices.Reinitialize();
        var created = ReinitializedNodes();
        try
        {
            // Assert - each contract resolves to the scanned class
            Assertions.AssertThat(TestServices.Resolver.Get<IMapPipeline>()).IsInstanceOf<MapPipeline>();
            Assertions.AssertThat(TestServices.Resolver.Get<IMeshTerrainPhase>()).IsInstanceOf<MeshTerrainPhase>();
            Assertions.AssertBool(TestServices.Resolver.Get<IGridMapGenerator>() is GridMapGenerator).IsTrue();
        }
        finally
        {
            QueueFreeAll(created);
        }
    }

    [TestCase]
    public static void ComposedRootSharesOneInstancePerContract()
    {
        // Arrange and act
        TestServices.Reinitialize();
        var created = ReinitializedNodes();
        try
        {
            // Assert - the scan registers each class as a singleton, so repeated resolves return one instance
            var pipeline = TestServices.Resolver.Get<IMapPipeline>();
            Assertions.AssertThat(pipeline).IsSame(TestServices.Resolver.Get<IMapPipeline>());
            var mesh = TestServices.Resolver.Get<IMeshTerrainPhase>();
            Assertions.AssertThat(mesh).IsSame(TestServices.Resolver.Get<IMeshTerrainPhase>());
            var grid = TestServices.Resolver.Get<IGridMapGenerator>();
            Assertions.AssertThat(grid).IsSame(TestServices.Resolver.Get<IGridMapGenerator>());
        }
        finally
        {
            QueueFreeAll(created);
        }
    }

    // Reinitialize adds an input service and a player reset service to the autoload; the tests free them.
    private static Node[] ReinitializedNodes() =>
        new[]
        {
            (Node)TestServices.Resolver.Get<IInputService>(), (Node)TestServices.Resolver.Get<IPlayerResetService>()
        };

    private static void QueueFreeAll(Node[] nodes)
    {
        foreach (var node in nodes)
            node.QueueFree();
    }
}
