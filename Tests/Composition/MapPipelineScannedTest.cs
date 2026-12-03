using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services.GridMapGeneration;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh;
using CardCleaner.Scripts.Features.Worldgen.Pipeline;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Composition;

/// <summary>
/// The map pipeline and its terrain phases are [Service] classes the composition root's scan builds.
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
    public static void ComposedRootResolvesThePipelineAndItsTerrainPhases()
    {
        // Arrange and act - the autoload composes; the scan builds each class from the registered data
        TestServices.Reinitialize();
        var created = ReinitializedNodes();
        try
        {
            // Assert - each resolves through its contract to the scanned class
            Assertions.AssertThat(TestServices.Resolver.Get<IMapPipeline>()).IsInstanceOf<MapPipeline>();
            Assertions.AssertThat(TestServices.Resolver.Get<IMeshTerrainPhase>()).IsInstanceOf<MeshTerrainPhase>();
            Assertions.AssertThat(TestServices.Resolver.Get<IGridTerrainPhase>()).IsInstanceOf<GridTerrainPhase>();
        }
        finally
        {
            QueueFreeAll(created);
        }
    }

    [TestCase]
    public static void ComposedRootSharesOneInstanceOfEach()
    {
        // Arrange and act
        TestServices.Reinitialize();
        var created = ReinitializedNodes();
        try
        {
            // Assert - the scan registers each as a singleton, so repeated resolves return one instance
            var pipeline = TestServices.Resolver.Get<IMapPipeline>();
            Assertions.AssertThat(pipeline).IsSame(TestServices.Resolver.Get<IMapPipeline>());
            var mesh = TestServices.Resolver.Get<IMeshTerrainPhase>();
            Assertions.AssertThat(mesh).IsSame(TestServices.Resolver.Get<IMeshTerrainPhase>());
            var grid = TestServices.Resolver.Get<IGridTerrainPhase>();
            Assertions.AssertThat(grid).IsSame(TestServices.Resolver.Get<IGridTerrainPhase>());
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
