using System;
using System.IO;
using System.Linq;
using CardCleaner.Tests.Architecture.DependencyGate;

namespace CardCleaner.Tests.Architecture;

/// <summary>Fixture build outputs for the generated sources the dependency gate compiles (#483).</summary>
[TestSuite]
public class GeneratedSourcesTest
{
    private const string TempPrefix = "generated-sources-";

    [TestCase]
    public static void GeneratedReadsOnlyTheGodotFilesOfOneConfiguration() => WithRoot(root =>
    {
        WriteBuildOutput(root);

        var generated = RepositorySources.Generated(root, "Debug");

        AssertThat(string.Join("\n", generated.Select(f => f.RelativePath))).IsEqual(
            ".godot/mono/temp/obj/Debug/generated/Godot.SourceGenerators/G1/B.generated.cs\n" +
            ".godot/mono/temp/obj/Debug/net8.0/generated/Godot.SourceGenerators/G2/A.generated.cs");
        AssertThat(string.Join("\n", generated.Select(f => f.Text))).IsEqual("// b\n// a");
    });

    [TestCase]
    public static void GeneratedOfAnEmptyConfigurationReadsNothing() => WithRoot(root =>
    {
        WriteBuildOutput(root);

        AssertThat(RepositorySources.Generated(root, "").Count).IsEqual(0);
    });

    [TestCase]
    public static void GeneratedOfARootWithoutABuildReadsNothing() => WithRoot(root =>
        AssertThat(RepositorySources.Generated(root, "Debug").Count).IsEqual(0));

    [TestCase]
    public static void BuildNamesTheMissingBuildWhenNothingWasGenerated() => WithRoot(root =>
    {
        var message = "";
        try
        {
            RepositoryClassGraph.Build(root);
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }

        // A plain build skips the compile while the assembly is current, so only a full rebuild writes the files.
        AssertThat(message).Contains("dotnet build CardCleaner.csproj --no-incremental");
    });

    private static void WithRoot(Action<string> body)
    {
        var root = Path.Combine(Path.GetTempPath(), TempPrefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            body(root);
        }
        finally
        {
            // Only the directory this case made is deleted.
            if (Path.GetFileName(root).StartsWith(TempPrefix, StringComparison.Ordinal))
                Directory.Delete(root, recursive: true);
        }
    }

    private static void WriteBuildOutput(string root)
    {
        Write(root, "Debug/generated/Godot.SourceGenerators/G1/B.generated.cs", "// b");
        Write(root, "Debug/net8.0/generated/Godot.SourceGenerators/G2/A.generated.cs", "// a");
        Write(root, "Release/generated/Godot.SourceGenerators/G1/C.generated.cs", "// c");
        Write(root, "Debug/generated/Other.Generator/G3/D.generated.cs", "// d");
        Write(root, "Debug/CardCleaner.AssemblyInfo.cs", "// info");
    }

    private static void Write(string root, string pathUnderObj, string text)
    {
        var path = Path.Combine(root, ".godot", "mono", "temp", "obj", pathUnderObj);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
