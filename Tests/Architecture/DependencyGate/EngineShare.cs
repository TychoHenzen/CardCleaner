using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CardCleaner.Tests.Architecture.DependencyGate;

/// <summary>
/// The engine-bound line share of #585: the share of the code lines under Scripts/ that sit in a class that needs the
/// engine, by the gate's own UI rule. <c>dotnet run --project tools/engine-share</c> prints it. A code line is a line
/// of a top-level type declaration that holds something other than a brace or a comment.
/// </summary>
internal static class EngineShare
{
    internal sealed record Share(int EngineLines, int Lines, int EngineClasses, int Classes)
    {
        public override string ToString() => string.Create(CultureInfo.InvariantCulture,
            $"engine-bound share: {100.0 * EngineLines / Lines:F1}% ({EngineLines:N0} of {Lines:N0} lines), " +
            $"{EngineClasses} of {Classes} classes need the engine");
    }

    /// <summary>The share of the checkout at <paramref name="projectRoot" />, which must have been built.</summary>
    internal static Share Measure(string projectRoot)
    {
        var graph = RepositoryClassGraph.Build(projectRoot);
        return Count(RepositorySources.Scripts(projectRoot), graph.ClassesByFile,
            LayerAnchors.UiClasses(graph.Classes), graph.Classes.Nodes.Count);
    }

    /// <summary>The share over <paramref name="scripts" />, with <paramref name="engine" /> the engine classes.</summary>
    internal static Share Count(IEnumerable<SourceFile> scripts,
        IReadOnlyDictionary<string, IReadOnlyList<string>> classesByFile, ICollection<string> engine, int classes)
    {
        var lines = 0;
        var engineLines = 0;
        foreach (var script in scripts)
        {
            var tree = CSharpSyntaxTree.ParseText(script.Text, ClassGraphExtractor.ParseOptions);
            foreach (var declaration in ClassGraphExtractor.TopLevelDeclarations(tree.GetRoot()))
            {
                var count = CodeLines(declaration);
                lines += count;
                if (classesByFile[script.RelativePath].Any(id => Declares(declaration, id) && engine.Contains(id)))
                    engineLines += count;
            }
        }

        return new Share(engineLines, lines, engine.Count, classes);
    }

    // A preprocessor line such as #region counts too, as the figures of the slices before this command did.
    private static int CodeLines(SyntaxNode declaration)
    {
        var lines = new HashSet<int>();
        var tokens = declaration.DescendantTokens()
            .Where(t => !t.IsKind(SyntaxKind.OpenBraceToken) && !t.IsKind(SyntaxKind.CloseBraceToken))
            .Select(t => t.GetLocation());
        var directives = declaration.DescendantTrivia().Where(t => t.IsDirective).Select(t => t.GetLocation());
        foreach (var location in tokens.Concat(directives))
            lines.Add(location.GetLineSpan().StartLinePosition.Line);
        return lines.Count;
    }

    // A class id is the type's name, followed by @ and a namespace when two types share it.
    private static bool Declares(SyntaxNode declaration, string id)
    {
        var name = declaration is BaseTypeDeclarationSyntax type
            ? type.Identifier.ValueText
            : ((DelegateDeclarationSyntax)declaration).Identifier.ValueText;
        return id == name || id.StartsWith(name + "@", StringComparison.Ordinal);
    }
}
