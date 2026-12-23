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

    private const string BrokenSource = """
        namespace Fixture.Broken;

        public class Holder { public Missing Field = null!; }
        """;

    private const string TypelessSource = """
        global using Missing.Namespace;
        """;

    private const string CallerSource = """
        namespace Fixture.Caller;

        public class Caller
        {
            public int Run() => Helper.Answer();
        }
        """;

    private const string HelperSource = """
        namespace Fixture.Caller;

        public static class Helper
        {
            public static int Answer() => 42;
        }
        """;

    private const string EngineEnumSource = """
        using Godot;

        namespace Fixture.Enums;

        public static class CursorModes
        {
            public static Input.MouseModeEnum For(bool claimed) =>
                claimed ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        }

        public class QualifiedMode { public Godot.Input.MouseModeEnum Mode; }

        public static class Poller { public static bool Pressed() => Input.IsActionPressed("jump"); }

        public static class Signals { public static System.Type Kind => typeof(Node.SignalName); }
        """;

    // A Godot enum is a value, also when it is nested in an engine class, so naming it does not need the engine.
    [TestCase]
    public static void NamingANestedGodotEnumIsNoEngineUse()
    {
        var result = ExtractSource("Scripts/Features/Fixture/Enums.cs", EngineEnumSource);
        var ui = LayerAnchors.UiClasses(result.Graph);

        AssertThat(result.ScriptErrors.Count).IsEqual(0);
        AssertThat(string.Join(",", ui)).IsEqual("Poller,Signals");
    }

    // The command that prints the engine-bound share of #585 counts these lines (tools/engine-share).
    [TestCase]
    public static void TheEngineShareCountsCodeAndDirectiveLinesOfTopLevelTypesOnly()
    {
        const string source = """
            namespace Fixture.Share;

            // A comment counts for nothing.
            public class Panel
            {
                #region state
                public int Width; // a trailing comment
                #endregion
            }

            /// <summary>Nor does a doc comment.</summary>
            public record Size(
                int Height);
            """;
        var result = ExtractSource("Scripts/Features/Fixture/Share.cs", source);

        var share = EngineShare.Count(result.Declarations, ["Panel"], 2);

        AssertThat(share.ToString())
            .IsEqual("engine-bound share: 66.7% (4 of 6 lines), 1 of 2 classes need the engine");
    }

    // Both are Slot in a namespace ending in Models, so the second one's id falls back to its full name.
    [TestCase]
    public static void TheEngineShareTellsSameNamedTypesApart()
    {
        const string source = """
            namespace Fixture.Data.Models
            {
                public class Slot { public int Width; }
            }

            namespace Fixture.View.Models
            {
                public class Slot : Godot.Node
                {
                    public int Height;
                    public int Depth;
                }
            }
            """;
        var result = ExtractSource("Scripts/Features/Fixture/Slots.cs", source);

        var share = EngineShare.Count(result.Declarations, LayerAnchors.UiClasses(result.Graph), 2);

        AssertThat(share.ToString())
            .IsEqual("engine-bound share: 75.0% (3 of 4 lines), 1 of 2 classes need the engine");
    }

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

    [TestCase]
    public static void CleanSourceReportsNoScriptErrors()
    {
        AssertThat(Shapes.Value.ScriptErrors.Count).IsEqual(0);
    }

    [TestCase]
    public static void UndefinedTypeIsNamedWithFileLineAndId()
    {
        var path = "Scripts/Features/Fixture/Broken.cs";

        var errors = ExtractSource(path, BrokenSource).ScriptErrors;

        AssertThat(errors.Count).IsEqual(1);
        AssertThat(errors[0].File).IsEqual(path);
        AssertThat(errors[0].Line).IsEqual(3);
        AssertThat(errors[0].Id).IsEqual("CS0246");
        AssertThat(errors[0].Message).Contains("Missing");
    }

    [TestCase]
    public static void ErrorInAFileWithoutTypesStillCounts()
    {
        var errors = ExtractSource("Scripts/Features/Fixture/Typeless.cs", TypelessSource).ScriptErrors;

        AssertThat(errors.Count).IsEqual(1);
        AssertThat(errors[0].Id).IsEqual("CS0246");
        AssertThat(errors[0].Line).IsEqual(1);
    }

    [TestCase]
    public static void SourcesCompiledAlongsideBindAndAddNoNode()
    {
        var result = ExtractSource("Scripts/Features/Fixture/Caller.cs", CallerSource,
            new SourceFile("addons/Fixture/Helper.cs", HelperSource));

        AssertThat(result.ScriptErrors.Count).IsEqual(0);
        AssertThat(result.Graph.Nodes.ContainsKey("Caller")).IsTrue();
        AssertThat(result.Graph.Nodes.ContainsKey("Helper")).IsFalse();
    }

    // One extraction for the suite: the source is fixed, the tests only read the graph, and each compilation against
    // the host's references costs about a quarter of a second.
    private static readonly Lazy<ClassGraphExtractor.Result> Shapes =
        new(() => ExtractSource("Scripts/Features/Fixture/Shapes.cs", Source));

    private static ClassGraph Extract() => Shapes.Value.Graph;

    private static ClassGraphExtractor.Result ExtractSource(string path, string text,
        params SourceFile[] alongside) =>
        ClassGraphExtractor.Extract([new SourceFile(path, text)], alongside, CompilationReferences.FromHost());
}
