using System;
using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>The shapes a reply gives engine values: numbers rounded to four places, objects by path and type.</summary>
public static class AutomationJson
{
    /// <summary>Values nested deeper than this are written as their text.</summary>
    public const int MaxDepth = 4;

    public static bool ExceedsMaxDepth(int depth) => depth > MaxDepth;

    public static JsonArray Numbers(params double[] values)
    {
        var array = new JsonArray();
        foreach (var v in values)
            array.Add(Math.Round(v, 4));
        return array;
    }

    public static JsonArray Of(Vector2 v) => Numbers(v.X, v.Y);

    public static JsonArray Of(Vector2I v) => Numbers(v.X, v.Y);

    public static JsonArray Of(Vector3 v) => Numbers(v.X, v.Y, v.Z);

    public static JsonArray Of(Vector3I v) => Numbers(v.X, v.Y, v.Z);

    public static JsonArray Of(Color c) => Numbers(c.R, c.G, c.B, c.A);

    public static JsonArray Of(Rect2 rect) => new(Of(rect.Position), Of(rect.Size));

    public static JsonObject NodeAt(string path, string type) => new() { ["node"] = path, ["type"] = type };

    public static JsonObject ResourceAt(string path, string type) => new() { ["resource"] = path, ["type"] = type };

    public static JsonObject Unplaced(string type) => new() { ["type"] = type };
}
