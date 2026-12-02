using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Microsoft.CodeAnalysis;

namespace CardCleaner.Tests.Architecture.DependencyGate;

internal static class CompilationReferences
{
    /// <summary>
    /// Compilation references from the running host: the framework's trusted platform assemblies plus GodotSharp and,
    /// when the host loaded it, GodotSharpEditor. The game assembly is never referenced, because its types would
    /// collide with the source types.
    /// </summary>
    public static IReadOnlyList<MetadataReference> FromHost()
    {
        var paths = new SortedSet<string>(FrameworkPaths(), StringComparer.OrdinalIgnoreCase);
        paths.UnionWith(GodotPaths());

        var gameAssembly = typeof(CompilationReferences).Assembly.Location;
        return paths.Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                                && !string.Equals(p, gameAssembly, StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToList();
    }

    /// <summary>
    /// The Newtonsoft.Json reference, taken from the output of the <paramref name="configuration" /> build under
    /// <paramref name="projectRoot" />, because Godot loads this package with no file path.
    /// </summary>
    public static MetadataReference NewtonsoftFromBuild(string projectRoot, string configuration) =>
        MetadataReference.CreateFromFile(
            Path.Combine(projectRoot, ".godot", "mono", "temp", "bin", configuration, "Newtonsoft.Json.dll"));

    private static string[] FrameworkPaths() =>
        AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string trusted
            ? trusted.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            : [];

    private static IEnumerable<string> GodotPaths()
    {
        yield return typeof(GodotObject).Assembly.Location;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!assembly.IsDynamic && string.Equals(assembly.GetName().Name, "GodotSharpEditor",
                    StringComparison.Ordinal))
                yield return assembly.Location;
        }
    }
}
