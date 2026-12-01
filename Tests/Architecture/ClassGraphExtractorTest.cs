using System;
using CardCleaner.Tests.Architecture.DependencyGate;

namespace CardCleaner.Tests.Architecture;

/// <summary>
/// Fixture sources for the Roslyn class-graph extraction of the dependency gate (#240 AC-6, AC-7). The suite runs in
/// the pull-request tier beside DependencyGateTest, which loads Roslyn anyway: in the unit tier its first compilation,
/// which loads and compiles Roslyn itself, took 1.7 to 4.6 s of the tier's 10 s budget on CI (#514).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ClassGraphExtractorTest
{
    private const string Source = """
        namespace Fixture.Shapes;

        public enum Suit { Hearts, Spades }

        public record CardFace(Suit Suit, int Rank);

        public interface IRandomSource { int Next(); }

        public class DrawContext
        {
            public IRandomSource Random = null!;
        }

        public class Outer
        {
            public class Inner { }
        }

        public class User
        {
            public Outer.Inner Field = new();
        }
        """;

    [TestCase]
    public static void NestedTypesFoldIntoTheirOuterType()
    {
        var graph = Extract();

        AssertThat(graph.Nodes.ContainsKey("Inner")).IsFalse();
        AssertThat(graph.Nodes.ContainsKey("Outer")).IsTrue();
        AssertThat(graph.Edges.ContainsKey(new EdgeKey("User", "Outer"))).IsTrue();
    }

    [TestCase]
    public static void RecordReferencingOnlyEnumsIsData()
    {
        var graph = Extract();
        var layers = LayerAnchors.Classify(graph);

        AssertThat(graph.Nodes["CardFace"].Role.ToString()).IsEqual(nameof(NodeRole.Data));
        AssertThat(layers["CardFace"].ToString()).IsEqual(nameof(Layer.Data));
    }

    [TestCase]
    public static void MethodFreeClassHoldingAnInterfaceServiceStaysInTheMiddleLayer()
    {
        var graph = Extract();
        var layers = LayerAnchors.Classify(graph);

        AssertThat(graph.Nodes["DrawContext"].Role.ToString()).IsEqual(nameof(NodeRole.Data));
        AssertThat(layers["IRandomSource"].ToString()).IsEqual(nameof(Layer.Contracts));
        AssertThat(layers["DrawContext"].ToString()).IsEqual(nameof(Layer.Middle));
    }

    // One extraction for the suite: the source is fixed, the tests only read the graph, and each compilation against
    // the host's references costs about a quarter of a second.
    private static readonly Lazy<ClassGraph> Graph = new(() =>
        ClassGraphExtractor.Extract([new SourceFile("Scripts/Features/Fixture/Shapes.cs", Source)], [],
            CompilationReferences.FromHost()).Graph);

    private static ClassGraph Extract() => Graph.Value;
}
