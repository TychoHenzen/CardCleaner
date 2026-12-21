using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Features.Signage;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     Text in the world is printed on something, as it is in a real shop: a sign board, a price tag, a card. No
///     shipped scene holds a label that turns to face the camera and floats in the air, and every sign board's text
///     fits on its board. The debug scenes are tools, not the game, so they are left out. A board in the tree prints
///     what <see cref="SignLayout" /> lays out, as internal children a scene never stores.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class NoFloatingTextSceneTest
{
    private const string ScenesRoot = "res://Scenes";
    private const string DebugScenes = "res://Scenes/Debug/";

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public static void NoShippedSceneHoldsALabelThatFacesTheCamera()
    {
        var floating = Collect(root => Descendants(root).OfType<Label3D>()
            .Where(label => label.Billboard != BaseMaterial3D.BillboardModeEnum.Disabled)
            .Select(label => root.GetPathTo(label).ToString()));

        AssertThat(string.Join(", ", floating)).IsEmpty();
    }

    [TestCase]
    public static void EverySignBoardFitsItsTextOnTheBoard()
    {
        var signs = Collect(root => Descendants(root).OfType<SignBoard>().Select(sign => sign.Name.ToString()));
        var overflowing = Collect(root => Descendants(root).OfType<SignBoard>()
            .Where(sign => !sign.TextFits)
            .Select(sign => $"{root.GetPathTo(sign)} \"{sign.Text}\""));

        AssertThat(signs.Count).IsGreater(0);
        AssertThat(string.Join(", ", overflowing)).IsEmpty();
    }

    [TestCase]
    public static async Task ABoardInTheTreePrintsItsTextFlatOnBothSidesAndHangsOnItsRods()
    {
        var root = AddNode(new Node3D { Name = "Root" });
        var sign = new SignBoard
        {
            Name = "Sign", Text = "Old", Size = new Vector2(1.2f, 0.4f), TwoSided = true,
            Mount = SignMount.Hanging, MountLength = 0.6f
        };
        root.AddChild(sign);
        sign.Owner = root;
        var green = new Color(0.35f, 0.95f, 0.45f);

        sign.Text = "For sale";
        sign.TextColor = green;

        foreach (var face in new[] { sign.FrontFace!, sign.BackFace! })
        {
            AssertThat(face.Text).IsEqual("For sale");
            AssertThat(face.Modulate).IsEqual(green);
            AssertThat(face.Billboard).IsEqual(BaseMaterial3D.BillboardModeEnum.Disabled);
            AssertBool(face.DoubleSided).IsFalse();
            AssertBool(face.Shaded).IsTrue();
            AssertFloat(face.Width * face.PixelSize).IsLessEqual(sign.Size.X);
        }

        // Each face is printed just off its own side of the board, never inside it.
        AssertFloat(sign.FrontFace!.Position.Z).IsGreater(sign.Thickness / 2f);
        AssertFloat(sign.BackFace!.Position.Z).IsLess(-sign.Thickness / 2f);
        AssertThat(AddNode(new SignBoard { Text = "OPEN" }).BackFace).IsNull();

        AssertBool(sign.FrontFace!.GlobalBasis.Z.Dot(sign.BackFace!.GlobalBasis.Z) < -0.99f).IsTrue();
        AssertThat(sign.MountParts.Count).IsEqual(2);
        var rod = sign.MountParts[0];
        AssertFloat(rod.Position.Y + rod.GetAabb().Position.Y).IsEqualApprox(0.2f, 0.001f);
        AssertFloat(rod.GetAabb().Size.Y).IsEqualApprox(0.6f, 0.001f);

        var packed = new PackedScene();
        AssertThat(packed.Pack(root)).IsEqual(Error.Ok);
        AssertThat(packed.GetState().GetNodeCount()).IsEqual(2);
        AssertThat(sign.GetChildCount()).IsEqual(0);

        sign.Screen = true; // Rebuilds the board, which queues the old parts for freeing.
        AssertBool(sign.FrontFace!.Shaded).IsFalse();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public static void AWordWiderThanTheBoardOrTooManyLinesDoNotFit()
    {
        var wide = AddNode(new SignBoard { Text = "CLOSED", Size = new Vector2(0.3f, 0.4f) });
        var tall = AddNode(new SignBoard { Text = "A\nB\nC\nD", Size = new Vector2(1.2f, 0.4f) });

        AssertBool(wide.TextFits).IsFalse();
        AssertThat(wide.FrontFace!.AutowrapMode).IsEqual(TextServer.AutowrapMode.Word);
        AssertBool(tall.TextFits).IsFalse();
    }

    // What the probe finds in each shipped scene, prefixed with the scene. A scene is instantiated but never added to
    // the tree, so what is read is what the file stores.
    private static List<string> Collect(System.Func<Node, IEnumerable<string>> probe)
    {
        var scenes = SceneFiles.Under(ScenesRoot).Where(path => !path.StartsWith(DebugScenes)).ToList();
        AssertThat(scenes.Count).IsGreater(0);

        var found = new List<string>();
        foreach (var scenePath in scenes)
        {
            var root = ShopSceneServices.Instantiate(GD.Load<PackedScene>(scenePath));
            found.AddRange(probe(root).Select(item => $"{scenePath}: {item}"));
            root.Free();
        }

        return found;
    }

    private static IEnumerable<Node> Descendants(Node node) =>
        node.GetChildren(true).SelectMany(child => Descendants(child).Prepend(child));
}
