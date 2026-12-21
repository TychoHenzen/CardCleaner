using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>Reads and pokes the nodes of the running tree for the inspection commands.</summary>
public sealed class InspectCommands(Node host) : IScenePort
{
    public ISceneNode? Resolve(string path) =>
        AutomationView.ResolveNode(host.GetTree(), path) is { } node ? new SceneNode(node) : null;

    public IEnumerable<ISceneNode> InGroup(string group) =>
        host.GetTree().GetNodesInGroup(group).Select(n => new SceneNode(n));

    public IEnumerable<ISceneNode> Named(string pattern) =>
        host.GetTree().Root.FindChildren(pattern, "", true, false).Select(n => new SceneNode(n));

    private sealed class SceneNode(Node node) : ISceneNode
    {
        public string Name => node.Name.ToString();

        public string Type => node.GetClass();

        public string Path => node.GetPath().ToString();

        public string? ScriptPath => node.GetScript().AsGodotObject() is Script script ? script.ResourcePath : null;

        public Vector3? Position => node is Node3D spatial ? spatial.GlobalPosition : null;

        public int ChildCount => node.GetChildCount();

        public IEnumerable<ISceneNode> Children => node.GetChildren().Select(child => new SceneNode(child));

        public bool IsClass(string type) => node.IsClass(type);

        public bool HasMethod(string method) => node.HasMethod(method);

        public JsonNode? Read(string name) => VariantJson.ToJson(node.GetIndexed(name));

        public JsonNode? Write(string name, JsonNode? value)
        {
            var current = node.GetIndexed(name);
            node.SetIndexed(name, VariantJson.FromJson(value, current.VariantType));
            return Read(name);
        }

        public JsonNode? Invoke(string method, IReadOnlyList<JsonNode?> args) =>
            VariantJson.ToJson(node.Call(method, args.Select(item => VariantJson.FromJson(item)).ToArray()));
    }
}
