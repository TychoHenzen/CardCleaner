using System.Linq;
using CardCleaner.Tests.Architecture.DependencyGate;

namespace CardCleaner.Tests.Architecture;

/// <summary>The text the dependency gate prints for compile errors in its own compile of Scripts/ (#483).</summary>
[TestSuite]
public class GateReportScriptErrorsTest
{
    [TestCase]
    public static void NoErrorsGiveNoFailure()
    {
        AssertThat(GateReport.ScriptErrorFailure([])).IsEqual("");
    }

    [TestCase]
    public static void ThreeErrorsAreCountedAndNamed()
    {
        ClassGraphExtractor.ScriptError[] errors =
        [
            new("Scripts/A.cs", 4, "CS0246", "no A"),
            new("Scripts/B.cs", 7, "CS1061", "no B"),
            new("Scripts/C.cs", 9, "CS0117", "no C"),
        ];

        var lines = GateReport.ScriptErrorFailure(errors).Split('\n');

        AssertThat(lines.Length).IsEqual(4);
        AssertThat(lines[0]).IsEqual("the gate's own compile of Scripts/ reported 3 error(s):");
        AssertThat(lines[1]).IsEqual("Scripts/A.cs(4): CS0246 no A");
        AssertThat(lines[2]).IsEqual("Scripts/B.cs(7): CS1061 no B");
        AssertThat(lines[3]).IsEqual("Scripts/C.cs(9): CS0117 no C");
    }

    [TestCase]
    public static void TwelveErrorsShowTenAndTheRest()
    {
        var errors = Enumerable.Range(1, 12)
            .Select(i => new ClassGraphExtractor.ScriptError($"Scripts/E{i}.cs", i, "CS0000", "m")).ToArray();

        var text = GateReport.ScriptErrorFailure(errors);
        var lines = text.Split('\n');

        AssertThat(lines.Length).IsEqual(12);
        AssertThat(lines[10]).IsEqual("Scripts/E10.cs(10): CS0000 m");
        AssertThat(lines[11]).IsEqual("and 2 more");
        AssertThat(text.Contains("E11.cs", System.StringComparison.Ordinal)).IsFalse();
    }
}
