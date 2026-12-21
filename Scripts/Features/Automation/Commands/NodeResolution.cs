using System;
using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>A node a command named: its class, and its position when it is a Node3D.</summary>
public sealed record TargetNode(string Type, Vector3? Position);

/// <summary>How a command's node path and target point are read.</summary>
public static class NodeResolution
{
    /// <summary>
    ///     Resolves an absolute path, a path relative to the current scene, or a unique <c>%Name</c>.
    ///     <paramref name="scene" /> is null when no scene is current.
    /// </summary>
    public static T? Resolve<T>(string path, Func<string, T?> fromRoot, T? scene, Func<T, string, T?> fromScene,
        Func<T, string, T?> anywhereIn) where T : class
    {
        if (path.StartsWith('/') || scene == null)
            return fromRoot(path);
        if (path == ".")
            return scene;
        return fromScene(scene, path) ?? fromRoot(path) ?? anywhereIn(scene, path);
    }

    /// <summary>
    ///     The point a command aims at: <c>target: [x, y, z]</c>, or the global position of <c>node</c> (a path from
    ///     the root or the current scene).
    /// </summary>
    public static Vector3 Target(JsonObject args, Func<string, TargetNode?> lookup)
    {
        if (args.OptionalNumbers("target", 3) is { } xyz)
            return new Vector3((float)xyz[0], (float)xyz[1], (float)xyz[2]);
        var path = args.OptionalString("node")
                   ?? throw new AutomationException("give \"target\": [x, y, z] or \"node\": path");
        var node = lookup(path) ?? throw new AutomationException($"no node at {path}");
        return node.Position ?? throw new AutomationException($"{path} is a {node.Type}, not a Node3D");
    }
}
