using System.Collections.Generic;
using System.Text.Json.Nodes;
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
