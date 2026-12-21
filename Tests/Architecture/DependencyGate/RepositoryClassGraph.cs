using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Godot;

namespace CardCleaner.Tests.Architecture.DependencyGate;

/// <summary>
/// The class graph of Scripts/ with its scene links, as the dependency gate measures it. Building one is a Roslyn
/// compilation of every script and addon file, several seconds of the gate's time, so one graph per test run is
/// shared: the gate measures it and SignatureLayerTest reads it. <see cref="Build" /> makes a fresh graph, which the
/// gate measures as its second, independent run. No caller may change a graph it is given.
/// </summary>
internal static class RepositoryClassGraph
{
    private static readonly Lazy<Graph> SharedGraph =
        new(() => Build(ProjectSettings.GlobalizePath("res://")), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>One built graph and the counts the gate prints about it.</summary>
    internal sealed record Graph(ClassGraph Classes, int Scripts, int AddonFiles, int GeneratedFiles, int References,
        IReadOnlyList<ClassGraphExtractor.ScriptError> ScriptErrors, int SceneLinks,
        IReadOnlyDictionary<string, IReadOnlyList<string>> ClassesByFile);

    /// <summary>The graph shared by every suite of this test run, built on first use.</summary>
    internal static Graph Shared => SharedGraph.Value;

    /// <summary>A graph built now from the files under <paramref name="projectRoot" />, scene links included.</summary>
    internal static Graph Build(string projectRoot)
    {
        var scripts = RepositorySources.Scripts(projectRoot);
        var addons = RepositorySources.Addons(projectRoot);
        var configuration = BuildConfiguration();
        var generated = RequiredGeneratedSources(projectRoot, configuration);
        var references = CompilationReferences.FromHost()
            .Append(CompilationReferences.NewtonsoftFromBuild(projectRoot, configuration)).ToList();
        var extracted = ClassGraphExtractor.Extract(scripts, [.. addons, .. generated], references);
        var links = SceneLinkReader.Read(RepositorySources.Scenes(projectRoot), extracted.ClassesByFile);
        foreach (var link in links) extracted.Graph.AddEdge(link.From, link.To, EdgeKind.MemberType, link.Count);
        return new Graph(extracted.Graph, scripts.Count, addons.Count, generated.Count, references.Count,
            extracted.ScriptErrors, links.Count, extracted.ClassesByFile);
    }

    // ASSUMPTION: the game assembly's AssemblyConfiguration attribute names its build's folder under .godot/mono/temp/.
    private static string BuildConfiguration() =>
        typeof(RepositoryClassGraph).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration
        ?? "";

    private static IReadOnlyList<SourceFile> RequiredGeneratedSources(string projectRoot, string configuration)
    {
        var generated = RepositorySources.Generated(projectRoot, configuration);
        if (generated.Count > 0) return generated;
        var folder = Path.Combine(projectRoot, ".godot", "mono", "temp", "obj", configuration);
        // A plain build skips the compile while the assembly is current, so only a full rebuild writes the files.
        throw new InvalidOperationException($"no Godot generated sources under {folder}: build first with " +
                                            "'dotnet build CardCleaner.csproj --no-incremental " +
                                            $"--configuration {configuration}'");
    }
}
