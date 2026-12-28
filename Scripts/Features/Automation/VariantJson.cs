using System.Linq;
using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     Converts Godot values to the JSON shapes of <see cref="AutomationJson" />, and the values
///     <see cref="ArgValues" /> reads from JSON to Variants.
/// </summary>
public static class VariantJson
{
    public static JsonNode? ToJson(Variant value, int depth = 0)
    {
        if (AutomationJson.ExceedsMaxDepth(depth))
            return value.ToString();
        return value.VariantType switch
        {
            Variant.Type.Nil => null,
            Variant.Type.Bool => value.AsBool(),
            Variant.Type.Int => value.AsInt64(),
            Variant.Type.Float => value.AsDouble(),
            Variant.Type.String or Variant.Type.StringName or Variant.Type.NodePath => value.AsString(),
            Variant.Type.Vector2 => AutomationJson.Of(value.AsVector2()),
            Variant.Type.Vector2I => AutomationJson.Of(value.AsVector2I()),
            Variant.Type.Vector3 => AutomationJson.Of(value.AsVector3()),
            Variant.Type.Vector3I => AutomationJson.Of(value.AsVector3I()),
            Variant.Type.Color => AutomationJson.Of(value.AsColor()),
            Variant.Type.Object => ObjectJson(value.AsGodotObject()),
            Variant.Type.Array => ArrayJson(value.AsGodotArray(), depth),
            Variant.Type.Dictionary => DictionaryJson(value.AsGodotDictionary(), depth),
            _ => value.ToString()
        };
    }

    /// <summary>Builds the Variant for <paramref name="type" /> from JSON; Nil means "whatever the JSON is".</summary>
    public static Variant FromJson(JsonNode? json, Variant.Type type = Variant.Type.Nil) =>
        ToVariant(ArgValues.Read(json, type));

    private static Variant ToVariant(ArgValue value)
    {
        var p = value.Parts;
        return value.Type switch
        {
            Variant.Type.Nil => default,
            Variant.Type.Bool => value.Flag,
            Variant.Type.Int => value.Whole,
            Variant.Type.Float => value.Real,
            Variant.Type.NodePath => new NodePath(value.Text),
            Variant.Type.StringName => new StringName(value.Text),
            Variant.Type.Vector2 => new Vector2(p[0], p[1]),
            Variant.Type.Vector2I => new Vector2I((int)p[0], (int)p[1]),
            Variant.Type.Vector3 => new Vector3(p[0], p[1], p[2]),
            Variant.Type.Vector3I => new Vector3I((int)p[0], (int)p[1], (int)p[2]),
            Variant.Type.Color => new Color(p[0], p[1], p[2], p[3]),
            Variant.Type.Array => new Godot.Collections.Array(value.Items.Select(ToVariant)),
            Variant.Type.Dictionary => Json.ParseString(value.Text),
            _ => value.Text
        };
    }

    private static JsonNode? ObjectJson(GodotObject? obj) =>
        obj switch
        {
            null => null,
            Node node when node.IsInsideTree() => AutomationJson.NodeAt(node.GetPath().ToString(), node.GetClass()),
            Resource resource => AutomationJson.ResourceAt(resource.ResourcePath, resource.GetClass()),
            _ => AutomationJson.Unplaced(obj.GetClass())
        };

    private static JsonArray ArrayJson(Godot.Collections.Array array, int depth)
    {
        var result = new JsonArray();
        foreach (var item in array)
            result.Add(ToJson(item, depth + 1));
        return result;
    }

    private static JsonObject DictionaryJson(Godot.Collections.Dictionary dictionary, int depth)
    {
        var result = new JsonObject();
        foreach (var (key, value) in dictionary)
            result[key.ToString()] = ToJson(value, depth + 1);
        return result;
    }
}
