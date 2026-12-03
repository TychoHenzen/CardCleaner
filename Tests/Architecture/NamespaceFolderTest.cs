using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CardCleaner.Tests.TestUtilities;

namespace CardCleaner.Tests.Architecture;

/// <summary>
/// A .cs file under Scripts/Features declares "CardCleaner." plus its folder path, or a parent folder's namespace down
/// to its feature folder, so a file in Worldgen/Wfc/Solving may declare CardCleaner.Scripts.Features.Worldgen.Wfc.
/// The check blanks comments and literals, then reports each other declaration as file:line, and names each file that
/// declares no namespace.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NamespaceFolderTest
{
    private const string FeaturesRoot = "res://Scripts/Features";
    private const string FeatureNamespacePrefix = "CardCleaner.Scripts.Features.";

    private static readonly Regex Declaration = new(
        @"(?<=^[ \t]*)namespace[ \t]+(?<name>[\w.]+)",
        RegexOptions.Multiline | RegexOptions.Compiled);

    [TestCase]
    public static void FeatureFilesDeclareTheirFolderOrAParentNamespace()
    {
        var files = SourceScan.CsFiles(FeaturesRoot);
        // A file that must stay in the scan. If the scan stops seeing it, the guard could pass on an empty set.
        AssertThat(files.Select(SourceScan.RelativePath).ToList())
            .Contains("Scripts/Features/Worldgen/AutoTiling/BitmaskType.cs");

        var hits = files.SelectMany(file => Violations(SourceScan.RelativePath(file), SourceScan.Blanked(file)));

        // Joined into one string so a failure names every offending file, not just how many there are.
        AssertThat(string.Join("\n", hits)).IsEmpty();
    }

    [TestCase]
    public static void FolderAndParentNamespacesAreAccepted()
    {
        const string path = "Scripts/Features/Worldgen/Wfc/Solving/Sample.cs";
        string[] accepted =
        {
            "CardCleaner.Scripts.Features.Worldgen.Wfc.Solving",
            "CardCleaner.Scripts.Features.Worldgen.Wfc",
            "CardCleaner.Scripts.Features.Worldgen",
        };

        foreach (var name in accepted)
        {
            AssertThat(Violations(path, $"namespace {name};\n")).IsEmpty();
        }
    }

    [TestCase]
    public static void OtherNamespacesAreReported()
    {
        const string path = "Scripts/Features/Shop/Checkout/Sample.cs";
        string[] rejected =
        {
            "CardCleaner.Features.Shop.Checkout",
            "CardCleaner.Scripts.Features.Shop.CheckoutSupport",
            "CardCleaner.Scripts.Features.Shop.Check",
            "CardCleaner.Scripts.Features.Shop.Checkout.Deeper",
            "CardCleaner.Scripts.Features",
        };

        foreach (var name in rejected)
        {
            AssertThat(string.Join("\n", Violations(path, $"namespace {name};\n")))
                .IsEqual($"{path}:1 namespace {name}");
        }
    }

    [TestCase]
    public static void MissingAndCommentedNamespacesAreHandled()
    {
        const string path = "Scripts/Features/Shop/Sample.cs";
        const string commented = "/*\nnamespace CardCleaner.Wrong;\n*/\n"
            + "namespace CardCleaner.Scripts.Features.Shop;\n";

        AssertThat(Violations(path, TestSuiteNamingTest.BlankCommentsAndStrings(commented))).IsEmpty();
        AssertThat(string.Join("\n", Violations(path, "public class Sample { }\n")))
            .IsEqual($"{path} declares no namespace");
    }

    private static List<string> Violations(string relative, string blanked)
    {
        var folder = "CardCleaner." + relative[..relative.LastIndexOf('/')].Replace('/', '.');
        var declarations = Declaration.Matches(blanked);
        if (declarations.Count == 0)
        {
            return new List<string> { $"{relative} declares no namespace" };
        }

        return declarations
            .Where(match => !Allowed(match.Groups["name"].Value, folder))
            .Select(match => SourceScan.FormatHit(relative, blanked, match))
            .ToList();
    }

    private static bool Allowed(string declared, string folder)
    {
        return string.Equals(declared, folder, StringComparison.Ordinal)
            || (declared.StartsWith(FeatureNamespacePrefix, StringComparison.Ordinal)
                && folder.StartsWith(declared + ".", StringComparison.Ordinal));
    }
}
