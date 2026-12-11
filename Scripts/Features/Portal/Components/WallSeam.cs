using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Hand.Components;
using CardCleaner.Scripts.Features.Card.Controllers;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Components;

/// <summary>
///     A glowing seam in a wall that opens into a doorway between the shop and the workshop. The backoffice seam
///     stays hidden until the player stands in the backoffice carrying a special card, then glows; the workshop's
///     way back is <see cref="AlwaysOpen" />. Coming close widens it into a bare opening in the wall, with a thin
///     glowing edge, that shows the area at <see cref="Exit" /> live through its <see cref="View" />, and stepping
///     into the opening moves the player to <see cref="Exit" /> with no cut: the camera keeps its offset to the
///     doorway and its facing relative to it. The player crosses only once the opening fills their view, so the
///     picture they looked at is the room they stand in. The node sits on the wall's face and the doorway faces its
///     local +Z, into the room. The decisions live in <see cref="SeamTriggerRule" />, <see cref="SeamPhaseRule" />,
///     <see cref="PortalTransform" /> and <see cref="PortalView" />; this node reads the scene, animates the glow and
///     door, drives the view, and applies the teleport (including the landing clearance check). It makes no sound.
/// </summary>
public partial class WallSeam : Node3D
{
    private const float DefaultOpenRange = 3.5f;
    private const float DefaultCloseRange = 4.5f;
    // A 2 m wide opening, 2.7 m tall from the floor (the node sits 1.5 m above it), crossed within 0.6 m of the
    // wall. From the player's eye 1.8 m above the floor and 0.6 m out, the opening fills their whole 75 degree
    // view, so nothing but the far side's picture is on screen at the moment they are moved there.
    private const float DefaultDoorHalfWidth = 1f;
    private const float DefaultCrossDepth = 0.6f;
    private const float DefaultDoorBottom = -1.5f;
    private const float DefaultDoorTop = 1.2f;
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

    /// <summary>The live picture of the far side, shown while the door is open or widening.</summary>
    [Export]
    public DoorwayView? View { get; set; }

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

    /// <summary>The see-through opening, local to this node.</summary>
    public DoorwayOpening Opening => new(DoorHalfWidth, DoorBottom, DoorTop);

    public bool GlowTextureLoaded { get; private set; }

    /// <summary>How many times the player has been moved through the doorway.</summary>
    public int CrossingCount { get; private set; }

    public override void _Ready()
    {
        GlowTextureLoaded = TryApplyGlowTexture();
        ApplyPhase(SeamPhase.Hidden, false);
    }

    public override void _Process(double delta)
    {
        UpdateView();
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
    ///     True when the doorway is always open, or the player is in the backoffice with a special card in hand.
    /// </summary>
    public bool IsTriggered()
    {
        if (AlwaysOpen)
            return true;

        var inBackoffice = Zone != null && Player != null && Zone.OverlapsBody(Player);
        var carried = (PlayerHand as IHand)?.Cards.OfType<CardController>()
            .Select(card => card.Signature).ToArray() ?? [];
        return SeamTriggerRule.ShouldShow(inBackoffice, carried);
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

        // The crack only glows while shut: once open, the opening's own thin edge is all that glows.
        if (Glow != null)
            Glow.Visible = phase == SeamPhase.Glowing;

        if (phase != SeamPhase.Open)
            _refusedThisOpening = false;

        SetDoor(phase == SeamPhase.Open, animate);
    }

    // The picture shows while the door is visible, so it appears as the door widens and is gone once it has shut.
    private void UpdateView()
    {
        if (View == null)
            return;

        var viewer = GetViewport()?.GetCamera3D();
        if (Exit == null || viewer == null || Door?.Visible != true)
        {
            View.Hide();
            return;
        }

        View.Show(GlobalTransform, Exit.GlobalTransform, viewer, Opening);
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
        if (!TryFindClearSpot(player, landing.Origin, out var spot))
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
        ILog.Print($"Wall seam crossed: player moved to {spot}");
    }

    private bool TryFindClearSpot(CharacterBody3D player, Vector3 landing, out Vector3 spot)
    {
        var shape = player.GetNodeOrNull<CollisionShape3D>("CollisionShape3D")?.Shape;
        var space = GetWorld3D().DirectSpaceState;
        for (var attempt = 0; attempt < LandingAttempts; attempt++)
        {
            spot = PortalTransform.Candidate(landing, attempt, LandingStep);
            if (shape == null || !Overlaps(space, shape, spot, player))
                return true;
        }

        spot = landing;
        return false;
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
