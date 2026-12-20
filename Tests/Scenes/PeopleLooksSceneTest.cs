using System.Linq;
using System.Threading.Tasks;
using Godot;
using CardCleaner.Scripts.Features.Shop.People;
using CardCleaner.Tests.TestUtilities;
using CardCleaner.Tests.TestUtilities.Helpers;

namespace CardCleaner.Tests.Scenes;

/// <summary>
///     The people of the shop: every look in <c>Data/Shop/PeopleLooks.tres</c> is a rigged model with every clip the
///     looks name, it stands as tall as a person, and the customer, the restocker and the cashier all wear one. A
///     figure wearing a hand-built model also shows the wiring of its <c>FigureActor</c>, <c>FigureStance</c> and
///     <c>FigureWardrobe</c> (the rules are in the unit tier): it stands on its origin, hides the placeholder, turns
///     its body, plays and loops its clips.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PeopleLooksSceneTest
{
    private const string LooksPath = "res://Data/Shop/PeopleLooks.tres";
    private const string CustomerScene = "res://Scenes/Shop/Customer.tscn";
    private const string RestockerScene = "res://Scenes/Shop/Restocker.tscn";
    private const string CashierFigurePath = "World/Storefront/CheckoutCounter/CashierFigure";
    private const float HeightTolerance = 0.05f;
    private const float Tolerance = 0.001f;
    private const float ActionSeconds = 0.2f;
    private const string MissingModel = "res://Tests/Scenes/no-such-person.glb";

    [AfterTest]
    public static void Teardown() => TestServices.Reset();

    [TestCase]
    public static void ThereAreTwelvePeopleToDrawFrom()
    {
        AssertThat(Looks().Models.Length).IsEqual(12);
        AssertThat(Looks().Models.Distinct().Count()).IsEqual(12);
    }

    [TestCase]
    public static void EveryLookIsARiggedPersonWithEveryClip()
    {
        var looks = Looks();
        var clips = System.Enum.GetValues<FigureClip>().Select(looks.ClipName).ToList();
        foreach (var path in looks.Models)
        {
            AssertBool(ResourceLoader.Exists(path)).OverrideFailureMessage($"{path} is missing").IsTrue();
            var model = GD.Load<PackedScene>(path).Instantiate<Node3D>();
            var player = model.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>()
                .FirstOrDefault();
            AssertThat(player).OverrideFailureMessage($"{path} has no animation player").IsNotNull();
            var missing = clips.Where(clip => !player!.HasAnimation(clip)).ToList();
            AssertThat(string.Join(", ", missing)).OverrideFailureMessage($"{path} lacks clips").IsEqual("");
            model.Free();
        }
    }

    [TestCase]
    public static void EveryLookStandsAPersonTallOnTheFloor()
    {
        var looks = Looks();
        for (var i = 0; i < looks.Models.Length; i++)
        {
            var figure = new HumanFigure { Looks = looks };
            AssertBool(figure.Wear(i)).IsTrue();

            var bounds = Bounds(figure.Model!, figure.Model!.Transform)!.Value;
            AssertFloat(bounds.Size.Y).IsEqualApprox(figure.Height, HeightTolerance);
            AssertFloat(bounds.Position.Y).IsEqualApprox(0f, HeightTolerance);
            figure.Free();
        }
    }

    [TestCase]
    public static void ACustomerIsDrawnFromThePeopleLooks()
    {
        var customer = GD.Load<PackedScene>(CustomerScene).Instantiate<Node3D>();
        var figure = customer.GetNode<HumanFigure>("Figure");

        AssertThat(figure.Looks?.ResourcePath).IsEqual(LooksPath);
        AssertThat(figure.Look).IsEqual(-1);
        AssertBool(figure.GetNode<Node3D>("Placeholder").Visible).IsTrue();
        customer.Free();
    }

    [TestCase]
    public static void TheRestockerWearsAFixedLook()
    {
        var restocker = GD.Load<PackedScene>(RestockerScene).Instantiate<Node3D>();
        var figure = restocker.GetNode<HumanFigure>("Figure");

        AssertThat(figure.Looks?.ResourcePath).IsEqual(LooksPath);
        AssertBool(figure.Wear(figure.Look)).IsTrue();
        restocker.Free();
    }

    [TestCase]
    public static void TheCashierWearsAFixedLookAndFacesTheQueue()
    {
        var shop = ShopSceneServices.Instantiate();
        var figure = shop.GetNode<HumanFigure>(CashierFigurePath);
        var queue = shop.GetNode<Node3D>("World/Storefront/CheckoutCounter/QueueSlot0");

        AssertThat(figure.Looks?.ResourcePath).IsEqual(LooksPath);
        AssertBool(figure.Wear(figure.Look)).IsTrue();
        var facing = figure.Transform.Basis * Vector3.Forward;
        var toQueue = (queue.Position - figure.Position).Normalized();
        AssertFloat(facing.Dot(toQueue)).IsGreater(0.99f);
        shop.Free();
    }

    [TestCase]
    public static void AWornModelStandsAtTheFigureHeightOnItsOriginAndHidesThePlaceholder()
    {
        var figure = AddNode(HandBuiltFigure());
        var placeholder = figure.GetNode<Node3D>("Placeholder");
        AssertBool(placeholder.Visible).IsTrue();

        figure.Put(HandBuiltModel());

        var bounds = Bounds(figure.Model!, figure.Model!.Transform)!.Value;
        AssertFloat(bounds.Size.Y).IsEqualApprox(figure.Height, Tolerance);
        AssertFloat(bounds.Position.Y).IsEqualApprox(0f, Tolerance);
        AssertBool(placeholder.Visible).IsFalse();
    }

    [TestCase]
    public static void AMissingModelKeepsThePlaceholderAndActsForNoTime()
    {
        var figure = AddNode(HandBuiltFigure());
        figure.Looks!.Models = [MissingModel];

        AssertBool(figure.Wear(0)).IsFalse();

        AssertThat(figure.Worn).IsEqual(-1);
        AssertBool(figure.GetNode<Node3D>("Placeholder").Visible).IsTrue();
        AssertFloat(figure.Act(FigureClip.PickUp)).IsEqual(0f);
    }

    [TestCase]
    public static void IdleAndWalkLoopAndActionsDoNot()
    {
        var figure = AddNode(HandBuiltFigure());

        figure.Put(HandBuiltModel());

        var player = figure.Animations!;
        AssertThat(player.GetAnimation("idle").LoopMode).IsEqual(Animation.LoopModeEnum.Linear);
        AssertThat(player.GetAnimation("walk").LoopMode).IsEqual(Animation.LoopModeEnum.Linear);
        AssertThat(player.GetAnimation("pick-up").LoopMode).IsEqual(Animation.LoopModeEnum.None);
        AssertThat(player.CurrentAnimation.ToString()).IsEqual("idle");
    }

    [TestCase]
    public static void AWalkingBodyTurnsTowardItsWalkAndPlaysTheWalkClipAtTheFeetSpeed()
    {
        var body = AddNode(new Node3D());
        var figure = HandBuiltFigure();
        body.AddChild(figure);
        figure.Put(HandBuiltModel());

        // A full second turns up to 540 degrees, so the body ends facing +X.
        figure.Follow(body, new Vector3(1.6f, 0f, 0f), 1.0);

        var forward = body.GlobalBasis * Vector3.Forward;
        AssertThat(new Vector3(forward.X, 0f, forward.Z).Normalized().IsEqualApprox(Vector3.Right)).IsTrue();
        AssertThat(figure.Playing).IsEqual(FigureClip.Walk);
        AssertThat(figure.Animations!.CurrentAnimation.ToString()).IsEqual("walk");
        AssertFloat(figure.Animations.SpeedScale).IsEqualApprox(1.6f / figure.Looks!.WalkClipSpeed, Tolerance);
    }

    [TestCase]
    public static void ALooksModelYawTurnsTheWornModelAboutTheUpAxis()
    {
        var figure = AddNode(new HumanFigure { Looks = new FigureLooks { ModelYawDegrees = 180f } });
        var model = HandBuiltModel();
        var face = new Node3D { Name = "Face", Position = new Vector3(0f, 0.9f, -0.2f) };
        model.AddChild(face);

        figure.Put(model);

        // The model's face is authored down -Z, so a yaw of 180 degrees leaves it on +Z.
        AssertThat(face.GlobalPosition.Z > 0f).OverrideFailureMessage("the face did not turn to +Z").IsTrue();
        AssertFloat(face.GlobalPosition.X).IsEqualApprox(0f, Tolerance);
    }

    [TestCase]
    public static void ABodyTurnsAtTheFigureTurnRate()
    {
        var body = AddNode(new Node3D());
        var figure = HandBuiltFigure();
        body.AddChild(figure);
        figure.Put(HandBuiltModel());

        // The default 540 degrees a second turns 54 degrees in 0.1 s, short of the 90 degrees to face +X.
        figure.Follow(body, new Vector3(1.6f, 0f, 0f), 0.1);

        AssertFloat(Mathf.Abs(Mathf.RadToDeg(body.GlobalRotation.Y))).IsEqualApprox(54f, 0.01f);
    }

    [TestCase]
    public static void AStandingBodyTurnsTowardThePointItFaces()
    {
        var body = AddNode(new Node3D());
        var figure = HandBuiltFigure();
        body.AddChild(figure);
        figure.Put(HandBuiltModel());

        figure.FaceToward(new Vector3(0f, 0f, 3f));
        figure.Follow(body, Vector3.Zero, 1.0);

        var forward = body.GlobalBasis * Vector3.Forward;
        AssertThat(new Vector3(forward.X, 0f, forward.Z).Normalized().IsEqualApprox(Vector3.Back)).IsTrue();
        AssertThat(figure.Playing).IsEqual(FigureClip.Idle);
    }

    [TestCase]
    public static async Task AnActionPlaysOnceAndTheLoopComesBack()
    {
        var figure = AddNode(HandBuiltFigure());
        figure.Put(HandBuiltModel());

        var seconds = figure.Act(FigureClip.PickUp);

        AssertFloat(seconds).IsEqualApprox(ActionSeconds, Tolerance);
        AssertThat(figure.Playing).IsEqual(FigureClip.PickUp);
        AssertThat(figure.Animations!.CurrentAnimation.ToString()).IsEqual("pick-up");
        var timeout = await BoundedWait.Until(() => figure.Playing == FigureClip.Idle, "the pick-up to end");
        AssertThat(timeout).OverrideFailureMessage(timeout ?? "the pick-up to end").IsNull();
        AssertThat(figure.Animations.CurrentAnimation.ToString()).IsEqual("idle");
    }

    [TestCase]
    public static void TheWalkLoopWaitsForAnActionToEndAndALoopClipIsNoAction()
    {
        var body = AddNode(new Node3D());
        var figure = HandBuiltFigure();
        body.AddChild(figure);
        figure.Put(HandBuiltModel());
        AssertFloat(figure.Act(FigureClip.Walk)).IsEqual(0f);

        figure.Act(FigureClip.Refuse);
        figure.Follow(body, new Vector3(1.6f, 0f, 0f), 0.016);

        AssertThat(figure.Playing).IsEqual(FigureClip.Refuse);
        AssertThat(figure.Animations!.CurrentAnimation.ToString()).IsEqual("emote-no");
    }

    // The yaw-0 figure, its capsule placeholder and default looks with no model files.
    private static HumanFigure HandBuiltFigure()
    {
        var figure = new HumanFigure { Looks = new FigureLooks() };
        figure.AddChild(new MeshInstance3D { Name = "Placeholder", Mesh = new CapsuleMesh() });
        return figure;
    }

    // A person 1 m tall, feet on its origin, with every clip the default looks name.
    private static Node3D HandBuiltModel()
    {
        var model = new Node3D();
        model.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.4f, 1f, 0.3f) },
            Position = new Vector3(0f, 0.5f, 0f),
        });
        var library = new AnimationLibrary();
        library.AddAnimation("idle", new Animation { Length = 1f });
        library.AddAnimation("walk", new Animation { Length = 1f });
        library.AddAnimation("pick-up", new Animation { Length = ActionSeconds });
        library.AddAnimation("interact-right", new Animation { Length = ActionSeconds });
        library.AddAnimation("emote-no", new Animation { Length = ActionSeconds });
        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        player.AddAnimationLibrary("", library);
        model.AddChild(player);
        return model;
    }

    private static FigureLooks Looks() => GD.Load<FigureLooks>(LooksPath);

    // The box around every mesh under node, in the frame toFrame maps node into.
    private static Aabb? Bounds(Node node, Transform3D toFrame)
    {
        Aabb? bounds = node is MeshInstance3D { Mesh: not null } mesh ? toFrame * mesh.GetAabb() : null;
        foreach (var child in node.GetChildren())
        {
            var childFrame = child is Node3D spatial ? toFrame * spatial.Transform : toFrame;
            if (Bounds(child, childFrame) is { } box)
                bounds = bounds is { } sofar ? sofar.Merge(box) : box;
        }

        return bounds;
    }
}
