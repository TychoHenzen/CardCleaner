using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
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
///     any hand. The workshop's way back is <see cref="AlwaysOpen" />. Coming close opens it into a doorway, and
///     stepping into the doorway moves the player to <see cref="Exit" /> with no cut: the camera keeps its offset to
///     the doorway and its facing relative to it. The node sits at the wall marker and the doorway faces its local
///     +Z, into the room.
///     The decisions live in <see cref="SeamTriggerRule" />, <see cref="SeamPhaseRule" /> and
///     <see cref="PortalTransform" />; this node reads the scene, animates the glow and door, and applies the
///     teleport (including the landing clearance check). It makes no sound.
/// </summary>
public partial class WallSeam : Node3D, ISaveable
{
    private const string PassedThroughKey = "passed";
    private const float DefaultOpenRange = 3.5f;
    private const float DefaultCloseRange = 4.5f;
    private const float DefaultDoorHalfWidth = 0.8f;
    private const float DefaultCrossDepth = 0.9f;
    private const float DefaultDoorBottom = -1.5f;
    private const float DefaultDoorTop = 0.9f;
    private const float LandingStep = 0.25f;
    private const int LandingAttempts = 5;
    private const float DoorTweenSeconds = 0.6f;
    private const float ClosedDoorScaleX = 0.05f;

    private Tween? _tween;
    private bool _warnedNoExit;
    private bool _refusedThisOpening;
    private bool _doorOpen;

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

    /// <summary>Optional pack texture for the glow. A missing file leaves the plain emissive material.</summary>
    [Export]
    public string GlowTexturePath { get; set; } = string.Empty;

    [Export]
    public float OpenRange { get; set; } = DefaultOpenRange;

    [Export]
    public float CloseRange { get; set; } = DefaultCloseRange;

    [Export]
    public float DoorHalfWidth { get; set; } = DefaultDoorHalfWidth;

    [Export]
    public float CrossDepth { get; set; } = DefaultCrossDepth;

    /// <summary>Local Y of the doorway floor, relative to the seam marker.</summary>
    [Export]
    public float DoorBottom { get; set; } = DefaultDoorBottom;

    /// <summary>Local Y of the doorway top, relative to the seam marker.</summary>
    [Export]
    public float DoorTop { get; set; } = DefaultDoorTop;

    public SeamPhase Phase { get; private set; } = SeamPhase.Hidden;

    public bool GlowTextureLoaded { get; private set; }

    /// <summary>How many times the player has been moved through the doorway.</summary>
    public int CrossingCount { get; private set; }

    /// <summary>
    ///     True once the player has been moved through this doorway on the current save. Saved with the slot; from
    ///     then on the seam no longer needs a special card in hand.
    /// </summary>
    public bool PassedThrough { get; private set; }

    /// <summary>
    ///     The seam's path in its scene, so the backoffice seam and the way back each save their own record.
    /// </summary>
    public StringName UniqueID => $"wall_seam:{(Owner == null ? Name : Owner.GetPathTo(this))}";

    public void Save(NodeSave save) => save.SetOrAddProperty(PassedThroughKey, PassedThrough);

    // Read as object: a typed read of a corrupt value throws and would stop every later saveable's load.
    public void Load(NodeSave save) =>
        PassedThrough = save.TryGetProperty<object>(PassedThroughKey, out var raw) && raw is true;

    public override void _Ready()
    {
        GlowTextureLoaded = TryApplyGlowTexture();
        ApplyPhase(SeamPhase.Hidden, false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Player == null)
            return;

        var next = SeamPhaseRule.Next(Phase, IsTriggered(), HorizontalDistanceToPlayer(), OpenRange, CloseRange);
        if (next != Phase)
            ApplyPhase(next, true);

        if (Phase == SeamPhase.Open
            && PortalTransform.HasCrossed(GlobalTransform, Player.GlobalPosition, DoorHalfWidth, CrossDepth,
                DoorBottom, DoorTop))
            TryCross();
    }

    /// <summary>
    ///     True when the doorway is always open, or the player is in the backoffice with a special card in hand or
    ///     after passing through it on this save.
    /// </summary>
    public bool IsTriggered()
    {
        if (AlwaysOpen)
            return true;

        var inBackoffice = Zone != null && Player != null && Zone.OverlapsBody(Player);
        var carried = (PlayerHand as IHand)?.Cards.OfType<CardController>()
            .Select(card => card.Signature).ToArray() ?? [];
        return SeamTriggerRule.ShouldShow(inBackoffice, PassedThrough, carried);
    }

    private float HorizontalDistanceToPlayer()
    {
        var offset = Player!.GlobalPosition - GlobalPosition;
        return new Vector2(offset.X, offset.Z).Length();
    }

    private void ApplyPhase(SeamPhase phase, bool animate)
    {
        var previous = Phase;
        Phase = phase;
        if (animate)
            ILog.Print($"Wall seam {previous} -> {phase}");

        if (Glow != null)
            Glow.Visible = phase != SeamPhase.Hidden;

        if (phase != SeamPhase.Open)
            _refusedThisOpening = false;

        SetDoor(phase == SeamPhase.Open, animate);
    }

    private void SetDoor(bool open, bool animate)
    {
        if (Door == null || (animate && open == _doorOpen))
            return;

        _doorOpen = open;
        _tween?.Kill();
        var target = open ? 1f : ClosedDoorScaleX;
        if (!animate || !IsInsideTree())
        {
            Door.Scale = new Vector3(target, 1f, 1f);
            Door.Visible = open;
            return;
        }

        Door.Visible = true;
        _tween = CreateTween();
        _tween.TweenProperty(Door, "scale:x", target, DoorTweenSeconds);
        if (!open)
            _tween.TweenCallback(Callable.From(() => Door.Visible = false));
    }

    private void TryCross()
    {
        if (Exit == null)
        {
            if (!_warnedNoExit)
                ILog.Warning("Wall seam has no Exit; the doorway leads nowhere");
            _warnedNoExit = true;
            return;
        }

        var player = Player!;
        var entry = GlobalTransform;
        var exit = Exit.GlobalTransform;
        var landing = PortalTransform.Map(player.GlobalTransform, entry, exit);
        if (FindClearSpot(player, landing.Origin) is not { } spot)
        {
            if (!_refusedThisOpening)
                ILog.Warning($"Wall seam crossing refused: no room to land near {landing.Origin}");
            _refusedThisOpening = true;
            return;
        }

        var velocity = PortalTransform.MapVelocity(player.Velocity, entry, exit);
        player.GlobalTransform = new Transform3D(landing.Basis, spot);
        player.Velocity = velocity;
        player.ResetPhysicsInterpolation();
        CrossingCount++;
        PassedThrough = true;
        ILog.Print($"Wall seam crossed: player moved to {spot}");
    }

    // The first spot near the landing where the player fits, or null when none of the tries has room.
    private Vector3? FindClearSpot(CharacterBody3D player, Vector3 landing)
    {
        var shape = player.GetNodeOrNull<CollisionShape3D>("CollisionShape3D")?.Shape;
        var space = GetWorld3D().DirectSpaceState;
        for (var attempt = 0; attempt < LandingAttempts; attempt++)
        {
            var spot = PortalTransform.Candidate(landing, attempt, LandingStep);
            if (shape == null || !Overlaps(space, shape, spot, player))
                return spot;
        }

        return null;
    }

    private static bool Overlaps(PhysicsDirectSpaceState3D space, Shape3D shape, Vector3 at, CharacterBody3D player)
    {
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, at),
            CollisionMask = player.CollisionMask,
            Exclude = [player.GetRid()]
        };
        return space.IntersectShape(query, 1).Count > 0;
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
