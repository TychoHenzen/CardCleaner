using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using CardCleaner.Scripts.Features.Shop.Building;
using CardCleaner.Scripts.Features.Shop.Expansion;
using CardCleaner.Scripts.Features.Shop.Ordering;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>
///     Carries one piece of furniture at a time through the shop: a box being placed from the player's hand, or a
///     placed piece being moved. The ghost shows the pose, and Confirm or Cancel ends the session. What the session
///     carries is a <see cref="PlacementSession" />, the keys are <see cref="PlacementKeys" />, and the physics check
///     is a <see cref="PlacementPreview" />.
/// </summary>
[Service(typeof(IFurniturePlacement))]
public partial class FurniturePlacementController : Node, IFurniturePlacement, IDependent
{
    private IServiceResolver? _services;
    private IControlHints? _hints;
    private readonly PlacementPreview _preview;
    private PlacementKeys? _keys;
    private PlacementSession? _session;

    public FurniturePlacementController()
    {
        _preview = new PlacementPreview { Name = "PlacementPreview" };
        AddChild(_preview);
    }

    [Export]
    public Node3D? FurnitureRoot { get; set; }

    [Export]
    public ShopNavigationRegion? Navigation { get; set; }

    /// <summary>The box of every furniture item, by the item's id; a packed piece goes back into its box.</summary>
    [Export]
    public OrderCatalog? Boxes { get; set; }

    /// <summary>Where a packed piece's box is added.</summary>
    [Export]
    public Node3D? BoxRoot { get; set; }

    /// <summary>
    ///     The delivery area that counts a packed box as an occupant, so a new order is not put on top of it.
    /// </summary>
    [Export]
    public DeliveryMarker? DeliveryPoint { get; set; }

    /// <summary>Resolved through the injected service resolver at startup; assignable directly in tests.</summary>
    public IShopExpansion? Expansion { get; set; }

    public bool IsActive => _session != null;

    public FurniturePose CurrentPose { get; private set; }

    public bool CurrentValid { get; private set; }

    /// <summary>When true, the camera aim is ignored so a test can place the pose directly.</summary>
    internal bool AimOverride { get; set; }

    /// <summary>The placed furniture under the camera's aim while no session is active, or null.</summary>
    internal PlacedFurniture? AimedFurniture { get; private set; }

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _keys = new PlacementKeys(
            this, new PlacementActions(() => Rotate(), () => Confirm(), Cancel, TryPickUpAimed, TryPackAimed));
        _services.Get<IShopExpansion>(expansion => Expansion ??= expansion);
        _services.Get<IInputService>(_keys.Bind);
        _services.Get<IControlHints>(hints => _hints = hints);
    }

    public override void _ExitTree()
    {
        _keys?.Unbind();
        _hints?.Clear(this);
        // A controller leaving the tree mid-move puts the carried piece back, so it is never left hidden.
        _session?.PutBack();
    }

    public override void _PhysicsProcess(double delta)
    {
        AimedFurniture = IsActive ? null : PlacementAim.Furniture(GetViewport());
        if (IsActive)
        {
            if (!AimOverride && PlacementAim.FloorPoint(GetViewport()) is var (x, z))
                AimAt(x, z);
            ProbePhysics();
        }

        PublishHints();
    }

    // The board drops repeated identical hints, so publishing every frame costs one comparison.
    private void PublishHints()
    {
        if (_hints == null)
            return;
        var hints = PlacementRules.Hints(
            IsActive, CurrentValid, AimedFurniture?.Item?.DisplayName, AimedFurniture?.CanPickUp ?? false);
        if (hints == null)
        {
            _hints.Clear(this);
            return;
        }

        _hints.Publish(this, hints);
    }

    public bool Begin(FurnitureBox box)
    {
        var item = box.Item;
        switch (PlacementRules.ForBox(IsActive, item != null, FurnitureRoot != null))
        {
            case PlacementRefusal.Busy:
                return false;
            case PlacementRefusal.Unusable:
                ILog.Error($"{Name} has no FurnitureRoot");
                return false;
            default:
                Start(PlacementSession.ForBox(item!, box));
                return true;
        }
    }

    public bool BeginMove(PlacedFurniture furniture)
    {
        var item = furniture.Item;
        var refusal = PlacementRules.ForPiece(IsActive, furniture.CanPickUp, FurnitureRoot != null && item != null);
        if (Refused(refusal, "Empty the shelf before moving it.", $"{Name} cannot move {furniture.Name}"))
            return false;

        var session = PlacementSession.ForMove(item!, furniture);
        Navigation?.Rebake();
        Start(session);
        return true;
    }

    public void AimAt(float x, float z)
    {
        if (!IsActive)
            return;
        CurrentPose = PlacementRules.AimAt(CurrentPose, x, z);
        Refresh();
    }

    public void Rotate()
    {
        if (!IsActive)
            return;
        CurrentPose = PlacementRules.Rotated(CurrentPose);
        Refresh();
    }

    public bool Confirm()
    {
        if (_session is not { } session)
            return false;

        // Rotate and aim only refresh the floor check; the physics check runs on the next tick. Judge the exact
        // pose being committed, so a confirm that follows a rotate within one tick cannot use the old clearance.
        ProbePhysics();
        if (!CurrentValid)
            return false;

        var effect = PlacementRules.AfterCommit(session.Commit(CurrentPose, FurnitureRoot));
        if (effect.RebakesNavigation)
            Navigation?.Rebake();
        if (effect.EndsSession)
            EndSession();
        return effect.Succeeded;
    }

    public void Cancel()
    {
        if (_session is not { } session)
            return;
        if (session.PutBack())
            Navigation?.Rebake();

        EndSession();
    }

    /// <summary>
    ///     Packs a placed piece back into its box: the box appears where the piece stood and the piece leaves the
    ///     shop. A shelf that holds stock is refused, as for a move, and so is a piece whose box cannot be made.
    /// </summary>
    public bool Pack(PlacedFurniture furniture)
    {
        var refusal = PlacementRules.ForPiece(
            IsActive, furniture.CanPickUp, Boxes != null && BoxRoot != null && furniture.Item != null);
        if (Refused(refusal, "Empty the shelf before packing it.", $"{Name} cannot pack {furniture.Name}"))
            return false;

        // The box is made first, so a piece whose box cannot be made stays standing.
        var pose = furniture.Pose;
        if (new FurnitureBoxSpawn(Boxes!, BoxRoot!, DeliveryPoint).At(furniture.Item!.Id, new Vector2(pose.X, pose.Z))
            == null)
            return false;

        // Out of the tree at once, so the rebake and the next floor check no longer see it.
        furniture.GetParent()?.RemoveChild(furniture);
        furniture.QueueFree();
        if (AimedFurniture == furniture)
            AimedFurniture = null;
        Navigation?.Rebake();
        return true;
    }

    // Turns a refusal into the log line it earns; only a busy controller says nothing.
    private static bool Refused(PlacementRefusal refusal, string stockedWarning, string unusableError)
    {
        switch (refusal)
        {
            case PlacementRefusal.Stocked:
                ILog.Warning(stockedWarning);
                break;
            case PlacementRefusal.Unusable:
                ILog.Error(unusableError);
                break;
        }

        return refusal != PlacementRefusal.None;
    }

    private void TryPickUpAimed()
    {
        if (!IsActive && AimedFurniture != null)
            BeginMove(AimedFurniture);
    }

    private void TryPackAimed()
    {
        if (!IsActive && AimedFurniture != null)
            Pack(AimedFurniture);
    }

    private void Start(PlacementSession session)
    {
        _session = session;
        CurrentPose = session.StartPose(PlacementRules.NewBoxStart);
        _preview.Open(session.Item);
        Refresh();
    }

    private void EndSession()
    {
        _session = null;
        CurrentValid = false;
        _preview.Close();
    }

    private void ProbePhysics()
    {
        if (_session is { } session && _preview.Probe(session.Item, CurrentPose))
            Refresh();
    }

    private void Refresh()
    {
        if (_session is not { } session)
            return;

        CurrentValid = PlacementRules.IsValid(
            _preview.Blocked,
            session.Item.Footprint,
            CurrentPose,
            PlacedFurniture.StandingRects(FurnitureRoot),
            ExpansionFloor.For(Expansion));
        if (!CurrentValid)
        {
            _preview.ShowInvalid(CurrentPose);
            return;
        }

        _preview.ShowValid(CurrentPose);
    }
}
