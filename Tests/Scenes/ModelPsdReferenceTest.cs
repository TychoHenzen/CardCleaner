using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CardCleaner.Tests.TestUtilities;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Godot loads every texture a model names while it imports that model, and it has no loader for .psd, so a model
/// that names one makes a cold import print "Can't open file from path". These checks read the files only.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public partial class ModelPsdReferenceTest
{
    [GeneratedRegex(@"[\w .()-]+\.psd", RegexOptions.IgnoreCase)]
    private static partial Regex PsdName();

    /// <summary>The .psd file names written in the model file <paramref name="bytes" />, each once.</summary>
    public static string[] PsdNames(byte[] bytes) =>
        PsdName().Matches(Encoding.Latin1.GetString(bytes)).Select(match => match.Value).Distinct().ToArray();

    [TestCase]
    public static void NoModelUnderAssetsNamesAPsdFile()
    {
        var models = Directory.GetFiles(
            ProjectSettings.GlobalizePath("res://Assets"), "*.fbx", SearchOption.AllDirectories);

        var naming = models
            .Select(path => (path, names: PsdNames(File.ReadAllBytes(path))))
            .Where(model => model.names.Length > 0)
            .Select(model => $"{SourceScan.RelativePath(model.path)} names {string.Join(", ", model.names)}");

        // An Assets submodule that is not initialised holds no model, which must not read as a pass.
        AssertThat(models.Length).IsGreater(0);
        AssertThat(string.Join(System.Environment.NewLine, naming)).IsEmpty();
    }

    [TestCase]
    public static void APsdPathInABinaryModelIsReportedByItsFileName()
    {
        // A binary .fbx holds a path as plain characters between binary fields.
        var bytes = Encoding.Latin1.GetBytes("\0\0\0U:/Textures/Dungeons_Texture.psd\0RelativeFilename");

        AssertThat(PsdNames(bytes)).ContainsExactly("Dungeons_Texture.psd");
    }
}
