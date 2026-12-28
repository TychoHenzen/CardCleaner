using System.Text.Json.Nodes;
using CardCleaner.Scripts.Features.Automation;
using Godot;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>How a node path and a target point are read.</summary>
[TestSuite]
public class NodeResolutionTest
{
    [TestCase("/root/a", "root:/root/a")]
    [TestCase(".", "scene")]
    [TestCase("child", "scene:child")]
    [TestCase("elsewhere", "root:elsewhere")]
    [TestCase("%Unique", "anywhere:%Unique")]
    public void APathResolvesFromTheRootTheSceneOrAnywhereUnderIt(string path, string expected)
    {
        var found = NodeResolution.Resolve(path,
            p => p is "/root/a" or "elsewhere" ? "root:" + p : null, "scene",
            (_, p) => p == "child" ? "scene:" + p : null, (_, p) => "anywhere:" + p);

        AssertThat(found).IsEqual(expected);
    }

    [TestCase]
    public void WithoutASceneOnlyTheRootResolves()
    {
        var found = NodeResolution.Resolve<string>("child", p => "root:" + p, null, (_, _) => null, (_, _) => null);

        AssertThat(found).IsEqual("root:child");
    }

    [TestCase]
    public void ATargetIsAPointOrTheNodesPositionOrAnError()
    {
        var point = NodeResolution.Target((JsonObject)JsonNode.Parse("{\"target\": [4, 5, 6]}")!, Lookup);
        var node = NodeResolution.Target(new JsonObject { ["node"] = "spatial" }, Lookup);

        AssertBool(point == new Vector3(4, 5, 6)).IsTrue();
        AssertBool(node == new Vector3(1, 2, 3)).IsTrue();
        AssertThat(Error(new JsonObject())).IsEqual("give \"target\": [x, y, z] or \"node\": path");
        AssertThat(Error(new JsonObject { ["node"] = "gone" })).IsEqual("no node at gone");
        AssertThat(Error(new JsonObject { ["node"] = "plain" })).IsEqual("plain is a Node, not a Node3D");
    }

    private static TargetNode? Lookup(string path) => path switch
    {
        "spatial" => new TargetNode("Node3D", new Vector3(1, 2, 3)),
        "plain" => new TargetNode("Node", null),
        _ => null
    };

    private static string Error(JsonObject args)
    {
        try
        {
            NodeResolution.Target(args, Lookup);
        }
        catch (AutomationException e)
        {
            return e.Message;
        }

        return "";
    }
}
