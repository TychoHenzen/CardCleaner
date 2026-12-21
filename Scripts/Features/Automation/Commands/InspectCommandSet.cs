using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>A node of the running scene tree, as the inspection commands read and poke it.</summary>
public interface ISceneNode
{
    string Name { get; }
    string Type { get; }
    string Path { get; }

    /// <summary>The resource path of the node's script, or null when it has none.</summary>
    string? ScriptPath { get; }

    /// <summary>The global position of a Node3D, else null.</summary>
    Vector3? Position { get; }

    int ChildCount { get; }
    IEnumerable<ISceneNode> Children { get; }
    bool IsClass(string type);
    bool HasMethod(string method);
    JsonNode? Read(string name);

    /// <summary>Sets the property from JSON as the property's type expects, and gives the value read back.</summary>
    JsonNode? Write(string name, JsonNode? value);

    JsonNode? Invoke(string method, IReadOnlyList<JsonNode?> args);
}

/// <summary>The engine calls the inspection commands make.</summary>
public interface IScenePort
{
    /// <summary>The node at a path, or null. See <see cref="NodeResolution.Resolve{T}" />.</summary>
    ISceneNode? Resolve(string path);

    IEnumerable<ISceneNode> InGroup(string group);

    /// <summary>Every node under the root whose name matches the glob.</summary>
    IEnumerable<ISceneNode> Named(string pattern);
}

/// <summary>Reads and pokes the scene tree: node listings, properties and method calls.</summary>
public static class InspectCommandSet
{
    private const int DefaultDepth = 2;
    private const int MaxFound = 200;

    public static void Register(ICommandTable table, IScenePort scene)
    {
        table.Add(new AutomationCommand("tree",
            "{node?: path (scene root), depth?: n (2)} -> names, types, children",
            args => Done(Tree(Require(scene, args.OptionalString("node") ?? "."),
                (int)args.Number("depth", DefaultDepth)))));
        table.Add(new AutomationCommand("find", "{group? | type? | name?: glob} -> matching node paths",
            args => Done(Find(scene, args))));
        table.Add(new AutomationCommand("get", "{node, property} -> the property value",
            args => Done(Require(scene, args.RequiredString("node")).Read(args.RequiredString("property")))));
        table.Add(new AutomationCommand("set", "{node, property, value} sets a property (vectors as arrays)",
            args => Done(Set(scene, args))));
        table.Add(new AutomationCommand("call", "{node, method, args?: []} calls a method -> its return value",
            args => Done(Call(scene, args))));
    }

    private static ISceneNode Require(IScenePort scene, string path) =>
        scene.Resolve(path) ?? throw new AutomationException($"no node at {path}");

    private static Task<JsonNode?> Done(JsonNode? result) => Task.FromResult(result);

    private static JsonObject Tree(ISceneNode node, int depth)
    {
        var entry = new JsonObject { ["name"] = node.Name, ["type"] = node.Type };
        if (node.ScriptPath is { } script)
            entry["script"] = script;
        if (node.Position is { } position)
            entry["position"] = AutomationJson.Of(position);
        if (node.ChildCount == 0)
            return entry;
        if (depth <= 0)
        {
            entry["children"] = node.ChildCount;
            return entry;
        }

        var children = new JsonArray();
        foreach (var child in node.Children)
            children.Add(Tree(child, depth - 1));
        entry["children"] = children;
        return entry;
    }

    // Type is matched here: the engine's own search knows only native classes and would drop a node whose script
    // is the type.
    private static JsonArray Find(IScenePort scene, JsonObject args)
    {
        var group = args.OptionalString("group");
        var type = args.OptionalString("type");
        var name = args.OptionalString("name");
        var nodes = group != null ? scene.InGroup(group) : scene.Named(name ?? "*");
        var found = new JsonArray();
        foreach (var node in nodes.Where(n => type == null || n.IsClass(type) || ScriptNamed(n, type)).Take(MaxFound))
            found.Add(node.Path);
        return found;
    }

    private static bool ScriptNamed(ISceneNode node, string type) =>
        node.ScriptPath is { } script && System.IO.Path.GetFileNameWithoutExtension(script) == type;

    private static JsonNode? Set(IScenePort scene, JsonObject args)
    {
        var node = Require(scene, args.RequiredString("node"));
        return node.Write(args.RequiredString("property"), args["value"]);
    }

    private static JsonNode? Call(IScenePort scene, JsonObject args)
    {
        var node = Require(scene, args.RequiredString("node"));
        var method = args.RequiredString("method");
        if (!node.HasMethod(method))
            throw new AutomationException($"{node.Path} has no method {method}");
        return node.Invoke(method, args["args"] is JsonArray list ? list.ToList() : Array.Empty<JsonNode?>());
    }
}
