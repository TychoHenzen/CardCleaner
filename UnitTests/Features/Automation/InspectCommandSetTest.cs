using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Automation;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Automation;

/// <summary>The inspection commands: the listing, the search and the property and method calls.</summary>
[TestSuite]
public class InspectCommandSetTest
{
    private IScenePort _scene = null!;
    private ICommandTable _table = null!;

    [BeforeTest]
    public void Setup()
    {
        _scene = Substitute.For<IScenePort>();
        _table = CommandTables.Create();
        InspectCommandSet.Register(_table, _scene);
    }

    [TestCase]
    public async Task TheListingStopsAtTheDepthAndCountsTheChildrenBelowIt()
    {
        var leaf = Node("Leaf", "Node");
        var middle = Node("Middle", "Node3D", leaf);
        middle.Position.Returns(new Vector3(1, 0, 0));
        var root = Node("Root", "Node", middle);
        root.ScriptPath.Returns("res://Root.cs");
        _scene.Resolve(".").Returns(root);

        var shallow = await _table.Run("tree", new JsonObject { ["depth"] = 1 });

        AssertThat(shallow.Result()).IsEqual(
            "{\"name\":\"Root\",\"type\":\"Node\",\"script\":\"res://Root.cs\",\"children\":"
            + "[{\"name\":\"Middle\",\"type\":\"Node3D\",\"position\":[1,0,0],\"children\":1}]}");
    }

    [TestCase]
    public async Task FindMatchesTheClassOrTheScriptNameInAGroupOrByName()
    {
        var player = Node("A", "CharacterBody3D");
        player.ScriptPath.Returns("res://PlayerController.cs");
        var other = Node("B", "Node");
        _scene.InGroup("player").Returns(new[] { player, other });
        _scene.Named("*").Returns(new[] { player, other });

        var byScript = await _table.Run("find",
            new JsonObject { ["group"] = "player", ["type"] = "PlayerController" });
        other.IsClass("Node").Returns(true);
        var byClass = await _table.Run("find", new JsonObject { ["type"] = "Node" });

        AssertThat(byScript.Result()).IsEqual("[\"/root/A\"]");
        AssertThat(byClass.Result()).IsEqual("[\"/root/B\"]");
    }

    [TestCase]
    public async Task GetSetAndCallReachTheNamedNodeOrSayWhatIsMissing()
    {
        var node = Node("A", "Node");
        node.Read("speed").Returns(JsonValue.Create(5));
        node.Write("speed", Arg.Any<JsonNode?>()).Returns(JsonValue.Create(7));
        node.HasMethod("go").Returns(true);
        node.Invoke("go", Arg.Any<IReadOnlyList<JsonNode?>>()).Returns(JsonValue.Create("gone"));
        _scene.Resolve("A").Returns(node);
        _scene.Resolve("Z").Returns((ISceneNode?)null);

        var got = await _table.Run("get", new JsonObject { ["node"] = "A", ["property"] = "speed" });
        var set = await _table.Run("set", new JsonObject { ["node"] = "A", ["property"] = "speed", ["value"] = 7 });
        var called = await _table.Run("call", new JsonObject { ["node"] = "A", ["method"] = "go" });
        var noMethod = await _table.Run("call", new JsonObject { ["node"] = "A", ["method"] = "fly" });
        var noNode = await _table.Run("get", new JsonObject { ["node"] = "Z", ["property"] = "speed" });

        AssertThat(got.Result()).IsEqual("5");
        AssertThat(set.Result()).IsEqual("7");
        AssertThat(called.Result()).IsEqual("\"gone\"");
        AssertThat(noMethod.Error()).IsEqual("/root/A has no method fly");
        AssertThat(noNode.Error()).IsEqual("no node at Z");
    }

    private static ISceneNode Node(string name, string type, params ISceneNode[] children)
    {
        var node = Substitute.For<ISceneNode>();
        node.Name.Returns(name);
        node.Type.Returns(type);
        node.Path.Returns("/root/" + name);
        node.ScriptPath.Returns((string?)null);
        node.Position.Returns((Vector3?)null);
        node.ChildCount.Returns(children.Length);
        node.Children.Returns(children);
        return node;
    }
}
