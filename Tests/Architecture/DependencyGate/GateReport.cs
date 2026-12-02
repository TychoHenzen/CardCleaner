using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CardCleaner.Tests.Architecture.DependencyGate;

/// <summary>
/// The printed report of a measurement (#240 AC-1, AC-2). Two measurements are equal when their lines are.
/// </summary>
internal static class GateReport
{
    private const int MaxErrorLines = 10;

    public static List<string> Lines(GateMeasurement m)
    {
        var names = m.Modules.Names;
        var gated = m.Gated;
        var lines = new List<string>
        {
            $"nodes {m.Graph.Nodes.Count}, edges {m.Graph.Edges.Count}",
            $"classes: data {m.LayerCount(Layer.Data)}, contracts {m.LayerCount(Layer.Contracts)}, " +
            $"middle {m.LayerCount(Layer.Middle)}, ui {m.LayerCount(Layer.UI)}",
            $"modules {m.RealModuleCount}, loose {m.Modules.Loose.Count}",
            "gated: " + string.Join(", ", GatedNumbers.Fields.Select(f => $"{f.Name} {f.Value(gated)}")),
            $"seams: defined {m.SeamCount(SeamKind.Defined)}, leaky {m.SeamCount(SeamKind.Leaky)}, " +
            $"missing {m.SeamCount(SeamKind.Missing)}",
        };

        var sizes = m.Modules.Module.GroupBy(p => p.Value).ToDictionary(g => g.Key, g => g.Count());
        var position = 0;
        foreach (var module in m.Order.Order.Where(sizes.ContainsKey))
            lines.Add($"order {++position}: {names[module]} ({sizes[module]} classes)");
        lines.Add("loose: " + string.Join(", ", m.Modules.Loose));
        foreach (var key in m.Order.UpEdges)
        {
            var edge = m.SpreadEdges[key];
            lines.Add($"up edge: {names[key.From]} -> {names[key.To]} weight {edge.Weight}: " +
                      string.Join(", ", edge.Pairs.Select(p => $"{p.From} -> {p.To} {p.Weight}")));
        }

        foreach (var loop in m.Order.Loops)
            lines.Add($"loop of {loop.Count}: " + string.Join(", ", loop.Select(x => names[x])));
        foreach (var seam in m.Seams.Where(s => s.Rating != SeamKind.Defined))
        {
            lines.Add($"seam {Label(seam.Rating)}: {names[seam.Modules.From]} -> {names[seam.Modules.To]}, top three " +
                      seam.TopThreeShare.ToString("0.00", CultureInfo.InvariantCulture) + ", concrete: " +
                      string.Join(", ", seam.Concrete) + (seam.ConcreteBack ? " (concrete back)" : ""));
        }

        lines.AddRange(UiLines(m));
        foreach (var component in m.Order.GreedyComponents)
        {
            lines.Add($"greedy order for {component.Count} modules: " +
                      string.Join(", ", component.Select(x => names[x])));
        }

        return lines;
    }

    /// <summary>One compile error of the gate's own compilation, in the form a compiler prints it.</summary>
    public static string ScriptErrorLine(ClassGraphExtractor.ScriptError error) =>
        $"{error.File}({error.Line}): {error.Id} {error.Message}";

    /// <summary>
    /// The failure text for the compile errors of Scripts/: empty for none, else the count, the first ten errors and
    /// how many more there are, one per line.
    /// </summary>
    public static string ScriptErrorFailure(IReadOnlyList<ClassGraphExtractor.ScriptError> errors)
    {
        if (errors.Count == 0) return "";
        var lines = new List<string> { $"the gate's own compile of Scripts/ reported {errors.Count} error(s):" };
        lines.AddRange(errors.Take(MaxErrorLines).Select(ScriptErrorLine));
        if (errors.Count > MaxErrorLines) lines.Add($"and {errors.Count - MaxErrorLines} more");
        return string.Join("\n", lines);
    }

    // The UI layer seen from inside (#484): its modules, their order, every up edge and every loop between them.
    private static List<string> UiLines(GateMeasurement m)
    {
        var ui = m.Ui;
        var names = ui.Modules.Names;
        var lines = new List<string>
        {
            $"ui modules {ui.Modules.Module.Values.Distinct().Count()}, loose {ui.Modules.Loose.Count}",
        };
        var sizes = ui.Modules.Module.GroupBy(p => p.Value).ToDictionary(g => g.Key, g => g.Count());
        var position = 0;
        foreach (var module in ui.Order.Order.Where(sizes.ContainsKey))
            lines.Add($"ui order {++position}: {names[module]} ({sizes[module]} classes)");
        lines.Add("ui loose: " + string.Join(", ", ui.Modules.Loose));
        foreach (var key in ui.Order.UpEdges)
        {
            var edge = ui.Edges[key];
            lines.Add($"ui up edge: {names[key.From]} -> {names[key.To]} weight {edge.Weight}: " +
                      string.Join(", ", edge.Pairs.Select(p => $"{p.From} -> {p.To} {p.Weight}")));
        }

        foreach (var loop in ui.Order.Loops)
            lines.Add($"ui loop of {loop.Count}: " + string.Join(", ", loop.Select(x => names[x])));
        return lines;
    }

    private static string Label(SeamKind kind) => kind switch
    {
        SeamKind.Defined => "defined",
        SeamKind.Leaky => "leaky",
        _ => "missing",
    };
}
