using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using CardCleaner.Scripts.Features.Automation;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The JSON shapes of replies and the values the commands read from JSON.</summary>
[TestSuite]
public class ArgValuesTest
{
    [TestCase]
    public void JsonDepthCutoffStartsBeyondMaximumDepth()
    {
        AssertBool(AutomationJson.ExceedsMaxDepth(AutomationJson.MaxDepth)).IsFalse();
        AssertBool(AutomationJson.ExceedsMaxDepth(AutomationJson.MaxDepth + 1)).IsTrue();
    }

    [TestCase]
    public void VectorsAreWrittenRoundedAndReadByTheTargetType()
    {
        var json = AutomationJson.Of(new Vector3(1, 2.500049f, -3));
        var back = ArgValues.Read(json, Variant.Type.Vector3);

        AssertThat(json.ToJsonString()).IsEqual("[1,2.5,-3]");
        AssertThat(back.Type).IsEqual(Variant.Type.Vector3);
        AssertThat(Text(back.Parts.Take(3))).IsEqual("1 2.5 -3");
        AssertThat(ArgValues.Read(JsonValue.Create(4.0), Variant.Type.Int).Whole).IsEqual(4L);
    }

    [TestCase]
    public void ColoursWithoutAlphaAreOpaqueAndShortVectorsArePaddedWithZero()
    {
        var colour = ArgValues.Read(JsonNode.Parse("[0.5, 1]"), Variant.Type.Color);
        var vector = ArgValues.Read(JsonNode.Parse("[2]"), Variant.Type.Vector2);

        AssertThat(Text(colour.Parts)).IsEqual("0.5 1 0 1");
        AssertThat(Text(vector.Parts)).IsEqual("2 0 0 0");
    }

    private static string Text(IEnumerable<float> parts) =>
        string.Join(" ", parts.Select(p => p.ToString(CultureInfo.InvariantCulture)));

    [TestCase]
    public void NumbersAndBoolsSentAsTextAreReadAndOtherTextIsRefused()
    {
        var whole = ArgValues.Read(JsonValue.Create("3"), Variant.Type.Int);
        var real = ArgValues.Read(JsonValue.Create("0.5"), Variant.Type.Float);
        var flag = ArgValues.Read(JsonValue.Create("true"), Variant.Type.Bool);

        AssertThat(whole.Type).IsEqual(Variant.Type.Int);
        AssertThat(whole.Whole).IsEqual(3L);
        AssertThat(real.Real).IsEqual(0.5);
        AssertBool(flag.Flag).IsTrue();
        AutomationException? thrown = null;
        try
        {
            ArgValues.Read(JsonValue.Create("fast"), Variant.Type.Float);
        }
        catch (AutomationException e)
        {
            thrown = e;
        }

        AssertThat(thrown?.Message).Contains("\"fast\" is not a Float");
    }

    [TestCase]
    public void WithoutATargetTypeTheJsonDecides()
    {
        var list = ArgValues.Read(JsonNode.Parse("[1, \"a\", true, null]"));
        var map = ArgValues.Read(JsonNode.Parse("{\"a\": 1}"));

        AssertThat(string.Join(" ", list.Items.Select(i => i.Type))).IsEqual("Float String Bool Nil");
        AssertThat(map.Type).IsEqual(Variant.Type.Dictionary);
        AssertThat(map.Text).IsEqual("{\"a\":1}");
        AssertThat(ArgValues.Read(null).Type).IsEqual(Variant.Type.Nil);
        AssertThat(ArgValues.Read(JsonValue.Create("x"), Variant.Type.NodePath).Type)
            .IsEqual(Variant.Type.NodePath);
        AssertThat(ArgValues.Read(JsonValue.Create("x"), Variant.Type.StringName).Type)
            .IsEqual(Variant.Type.StringName);
    }

    [TestCase]
    public void ObjectsAreDescribedByPathAndType()
    {
        AssertThat(AutomationJson.NodeAt("/root/a", "Node").ToJsonString())
            .IsEqual("{\"node\":\"/root/a\",\"type\":\"Node\"}");
        AssertThat(AutomationJson.ResourceAt("res://a", "Mesh").ToJsonString())
            .IsEqual("{\"resource\":\"res://a\",\"type\":\"Mesh\"}");
        AssertThat(AutomationJson.Unplaced("Object").ToJsonString()).IsEqual("{\"type\":\"Object\"}");
        AssertThat(AutomationJson.Of(new Rect2(1, 2, 3, 4)).ToJsonString()).IsEqual("[[1,2],[3,4]]");
    }
}
