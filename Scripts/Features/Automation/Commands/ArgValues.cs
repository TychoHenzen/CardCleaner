using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;

namespace CardCleaner.Scripts.Features.Automation;

/// <summary>
///     Reads JSON as the value a property or argument of a Variant type expects; Nil means "whatever the JSON is".
/// </summary>
public static class ArgValues
{
    public static ArgValue Read(JsonNode? json, Variant.Type type = Variant.Type.Nil) =>
        json switch
        {
            null => new ArgValue(Variant.Type.Nil),
            JsonArray array when Vectorish(type) => Vector(array, type),
            JsonArray array => new ArgValue(Variant.Type.Array) { Items = array.Select(i => Read(i)).ToList() },
            JsonObject => new ArgValue(Variant.Type.Dictionary) { Text = json.ToJsonString() },
            _ => Scalar((JsonValue)json, type)
        };

    private static ArgValue Scalar(JsonValue value, Variant.Type type) =>
        value.GetValueKind() switch
        {
            JsonValueKind.True or JsonValueKind.False =>
                new ArgValue(Variant.Type.Bool) { Flag = value.GetValue<bool>() },
            JsonValueKind.Number when type == Variant.Type.Int =>
                new ArgValue(Variant.Type.Int) { Whole = (long)value.GetValue<double>() },
            JsonValueKind.Number => new ArgValue(Variant.Type.Float) { Real = value.GetValue<double>() },
            _ when type is Variant.Type.Int or Variant.Type.Float or Variant.Type.Bool =>
                ParseText(value.GetValue<string>(), type),
            _ => new ArgValue(type is Variant.Type.NodePath or Variant.Type.StringName ? type : Variant.Type.String)
                { Text = value.GetValue<string>() }
        };

    // A number or bool sent as text ("3", "0.5", "true"); anything else is refused, not stored as text.
    private static ArgValue ParseText(string text, Variant.Type type)
    {
        var invariant = CultureInfo.InvariantCulture;
        if (type == Variant.Type.Int && long.TryParse(text, NumberStyles.Integer, invariant, out var whole))
            return new ArgValue(type) { Whole = whole };
        if (type == Variant.Type.Float && double.TryParse(text, NumberStyles.Float, invariant, out var real))
            return new ArgValue(type) { Real = real };
        if (type == Variant.Type.Bool && bool.TryParse(text, out var flag))
            return new ArgValue(type) { Flag = flag };
        throw new AutomationException($"\"{text}\" is not a {type}");
    }

    private static bool Vectorish(Variant.Type type) =>
        type is Variant.Type.Vector2 or Variant.Type.Vector2I or Variant.Type.Vector3 or Variant.Type.Vector3I
            or Variant.Type.Color;

    private static ArgValue Vector(JsonArray array, Variant.Type type)
    {
        var n = new float[4];
        if (type == Variant.Type.Color)
            n[3] = 1f;
        for (var i = 0; i < array.Count && i < n.Length; i++)
            n[i] = (float)(array[i]?.GetValue<double>() ?? 0d);
        return new ArgValue(type) { Parts = n };
    }
}
