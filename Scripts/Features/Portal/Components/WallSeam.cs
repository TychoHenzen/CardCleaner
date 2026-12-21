using System.Linq;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;
using Saveable;

namespace CardCleaner.Scripts.Features.Portal.Components;

/// <summary>
///     A glowing seam in a wall that opens into a doorway between the shop and the workshop. The backoffice seam
///     stays hidden until the player stands in the backoffice carrying a special card, then glows; once the player
///     has passed through it on the save (<see cref="PassedThrough" />, saved with the slot) it glows there with
///     any hand. The workshop's way back is <see cref="AlwaysOpen" />. Coming close widens it into a bare opening,
///     with a thin glowing edge, that shows <see cref="Exit" /> live through its view child
///     (<see cref="ViewNode" />). The wall's collision has a gap at the opening, shut by <see cref="Plug" /> unless
///     the doorway is open, and the player is moved to the far side with no cut, keeping their offset and facing
///     relative to the doorway, once their eye reaches the doorway's plane. The node sits on the wall's face and
///     faces its local +Z, into the room. The state and its rules live in <see cref="ISeamDoorway" />,
///     <see cref="SeamTriggerRule" />, <see cref="SeamPhaseRule" /> and <see cref="PortalTransform" />.
/// </summary>
public partial class WallSeam : Node3D, ISaveable
{
    private const string PassedThroughKey = "passed";
    private const float DefaultOpenRange = 3.5f;
    private const float DefaultCloseRange = 4.5f;
    // A 2 m by 2.7 m opening: the node sits 1.5 m above the floor.
    private const float DefaultDoorHalfWidth = 1f;
    private const float DefaultDoorBottom = -1.5f;
    private const float DefaultDoorTop = 1.2f;
    private const float DoorTweenSeconds = 0.6f;

    /// <summary>The name of the doorway scene's child that shows the far side live while the door is visible.</summary>
    public const string ViewNode = "View";

    // The player's camera, whose position is the eye that crosses the doorway.
    private const string EyeCameraPath = "Head/Camera3D";

    private Tween? _tween;

    /// <summary>The backoffice room volume. Decides whether the player is "in the backoffice".</summary>
    [Export]
    public Area3D? Zone { get; set; }

    /// <summary>
    ///     The player's hand (an <see cref="IHand" />; Godot cannot export an interface): its cards decide whether the
    ///     seam shows.
    /// </summary>
    [Export]
    public Node3D? PlayerHand { get; set; }

    [Export]
    public CharacterBody3D? Player { get; set; }

    /// <summary>
    ///     Where the doorway leads. It is placed like the seam marker, at the doorway's height above its floor,
    ///     because the teleport keeps the player's height offset, and turned the way the player should walk on.
    /// </summary>
    [Export]
    public Node3D? Exit { get; set; }

    /// <summary>Shows without a zone or a special card, for a doorway the player must always be able to use.</summary>
    [Export]
    public bool AlwaysOpen { get; set; }

    [Export]
    public MeshInstance3D? Glow { get; set; }

    [Export]
    public Node3D? Door { get; set; }

    /// <summary>
    ///     The wall's collision across the opening. It is solid while the doorway is not open, so the wall stands
    ///     unless the player holds a special card and the door has opened. A doorway that is always open leaves it
    ///     unset: its wall has a permanent gap.
    /// </summary>
    [Export]
    public CollisionShape3D? Plug { get; set; }

    /// <summary>Optional pack texture for the glow. A missing file leaves the plain emissive material.</summary>
    [Export]
    public string GlowTexturePath { get; set; } = string.Empty;

    [Export]
    public float OpenRange { get; set; } = DefaultOpenRange;

    [Export]
    public float CloseRange { get; set; } = DefaultCloseRange;

    [Export]
    public float DoorHalfWidth { get; set; } = DefaultDoorHalfWidth;

    /// <summary>Local Y of the doorway floor, relative to the seam marker.</summary>
    [Export]
    public float DoorBottom { get; set; } = DefaultDoorBottom;

    /// <summary>Local Y of the doorway top, relative to the seam marker.</summary>
    [Export]
    public float DoorTop { get; set; } = DefaultDoorTop;

    /// <summary>The seam's phase, its crossings and the decisions of its door.</summary>
    internal ISeamDoorway Model { get; } = SeamDoorways.Create();

    public SeamPhase Phase => Model.Phase;

    /// <summary>The see-through opening, local to this node.</summary>
    public DoorwayOpening Opening => new(DoorHalfWidth, DoorBottom, DoorTop);

    public bool GlowTextureLoaded { get; private set; }

    /// <summary>How many times the player has been moved through the doorway.</summary>
    public int CrossingCount => Model.CrossingCount;

    /// <summary>
    ///     True once the player has been moved through this doorway on the current save. Saved with the slot; from
    ///     then on the seam no longer needs a special card in hand.
    /// </summary>
    public bool PassedThrough => Model.PassedThrough;

    /// <summary>
    ///     The seam's path in its scene, so the backoffice seam and the way back each save their own record.
    /// </summary>
    public StringName UniqueID => $"wall_seam:{(Owner == null ? Name : Owner.GetPathTo(this))}";

    public void Save(NodeSave save) => save.SetOrAddProperty(PassedThroughKey, PassedThrough);

    // Read as object: a typed read of a corrupt value throws and would stop every later saveable's load.
    public void Load(NodeSave save) =>
        Model.Restore(save.TryGetProperty<object>(PassedThroughKey, out var raw) ? raw : null);

    public override void _Ready()
    {
        GlowTextureLoaded = TryApplyGlowTexture();
        StartHidden();
    }

    public override void _Process(double delta)
    {
        UpdateView();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Player == null)
            return;

        var offset = Player.GlobalPosition - GlobalPosition;
        if (Model.Advance(IsTriggered(), offset, OpenRange, CloseRange))
        {
            ApplyPhase();
            MoveDoor(Phase == SeamPhase.Open, true);
        }

        UpdateCrossing();
    }

    // The player's eye, not their body, decides: once it reaches the doorway's plane the wall around the opening is
    // edge-on and none of it is on screen. Only a player who came from the room side crosses, so one who walks into
    // the opening from the wall's other side (the workshop's way back is a real gap) just walks through it.
    private void UpdateCrossing()
    {
        var eye = EyePosition();
        if (Model.WantsCrossing(ToLocal(eye).Z, GlobalTransform, eye, Opening))
            Cross(Player!);
    }

    // Where the player looks from: their camera, or their body when they have none.
    private Vector3 EyePosition()
    {
        return Player!.GetNodeOrNull<Camera3D>(EyeCameraPath)?.GlobalPosition ?? Player.GlobalPosition;
    }

    /// <summary>
    ///     True when the doorway is always open, or the player is in the backoffice with a special card in hand or
    ///     after passing through it on this save.
    /// </summary>
    public bool IsTriggered()
    {
        var inBackoffice = Zone != null && Player != null && Zone.OverlapsBody(Player);
        var carried = (PlayerHand as IHand)?.Cards.OfType<CardController>().Select(card => card.Signature) ?? [];
        return Model.IsTriggered(AlwaysOpen, inBackoffice, carried);
    }

    // The doorway starts hidden with its door shut at once, so nothing is logged and nothing animates.
    private void StartHidden()
    {
        ApplyPhase();
        MoveDoor(false, false);
    }

    private void ApplyPhase()
    {
        // The crack only glows while shut: once open, the opening's own thin edge is all that glows.
        if (Glow != null)
            Glow.Visible = Phase == SeamPhase.Glowing;

        if (Plug != null)
            Plug.Disabled = Phase == SeamPhase.Open;
    }

    // The picture shows while the door is visible, so it appears as the door widens and is gone once it has shut.
    private void UpdateView()
    {
        var passage = Exit != null && Door?.Visible == true
            ? new DoorwayPassage(GlobalTransform, Exit.GlobalTransform, Opening)
            : (DoorwayPassage?)null;
        GetNodeOrNull<DoorwayView>(ViewNode)?.Follow(passage, GetViewport()?.GetCamera3D());
    }

    private void MoveDoor(bool open, bool animate)
    {
        if (Door == null || Model.MoveDoor(open, animate) is not { } move)
            return;

        _tween?.Kill();
        if (!move.Animate || !IsInsideTree())
        {
            Door.Scale = new Vector3(move.ScaleX, 1f, 1f);
            Door.Visible = move.Open;
            return;
        }

        Door.Visible = true;
        _tween = CreateTween();
        _tween.TweenProperty(Door, "scale:x", move.ScaleX, DoorTweenSeconds);
        if (!move.Open)
            _tween.TweenCallback(Callable.From(() => Door.Visible = false));
    }

    private void Cross(CharacterBody3D player)
    {
        var crossing = Model.Cross(GlobalTransform, Exit?.GlobalTransform, player.GlobalTransform, player.Velocity,
            FitsAt(player));
        if (crossing is not { } step)
            return;

        player.GlobalTransform = step.Landing;
        player.Velocity = step.Velocity;
        player.ResetPhysicsInterpolation();
    }

    // Whether the player's shape is clear of everything at a spot; a player without a shape fits anywhere.
    private System.Func<Vector3, bool> FitsAt(CharacterBody3D player)
    {
        var shape = player.GetNodeOrNull<CollisionShape3D>("CollisionShape3D")?.Shape;
        if (shape == null)
            return _ => true;

        var space = GetWorld3D().DirectSpaceState;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            CollisionMask = player.CollisionMask,
            Exclude = [player.GetRid()]
        };
        return spot =>
        {
            query.Transform = new Transform3D(Basis.Identity, spot);
            return space.IntersectShape(query, 1).Count == 0;
        };
    }

    private bool TryApplyGlowTexture()
    {
        if (Glow?.MaterialOverride is not StandardMaterial3D material
            || string.IsNullOrEmpty(GlowTexturePath)
            || !ResourceLoader.Exists(GlowTexturePath))
            return false;

        var texture = ResourceLoader.Load<Texture2D>(GlowTexturePath);
        if (texture == null)
            return false;

        var textured = (StandardMaterial3D)material.Duplicate();
        textured.AlbedoTexture = texture;
        textured.EmissionTexture = texture;
        Glow.MaterialOverride = textured;
        return true;
    }
}
