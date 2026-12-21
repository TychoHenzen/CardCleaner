using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Shop.Day;
using CardCleaner.Scripts.Features.Shop.People;
using CardCleaner.Scripts.Features.Shop.Staff;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Restocking;

/// <summary>
///     The hired restocker's body. Its <see cref="Model" /> decides each move; this node resolves the services,
///     builds the world the model works in (the tree, the hands and the navigation agent), steps the model each
///     physics frame and shows the body and its figure while the restocker is hired.
/// </summary>
public partial class Restocker : CharacterBody3D, IDependent
{
    private const float DefaultMoveSpeed = 2.5f;
    private const float DefaultStuckSeconds = 8f;
    private const float DefaultPickupRadius = 4f;

    private IServiceResolver? _services;
    private IStaffService? _staff;
    private HumanFigure? _figure;

    public Restocker() => Model = RestockerBrains.Create();

    /// <summary>The restocker's decisions: what to scan, fetch and shelve.</summary>
    public IRestockerBrain Model { get; }

    [Export] public float MoveSpeed { get; set; } = DefaultMoveSpeed;

    [Export] public float StuckSeconds { get; set; } = DefaultStuckSeconds;

    /// <summary>How far from a shelf a loose pack still counts as stock to collect.</summary>
    [Export] public float PickupRadius { get; set; } = DefaultPickupRadius;

    [Export]
    public float ScanSeconds
    {
        get => Model.ScanSeconds;
        set => Model.ScanSeconds = value;
    }

    /// <summary>Free product-shelf seats needed before a box is unpacked (see <see cref="RestockPlanner" />).</summary>
    [Export]
    public int BoxUnpackThreshold
    {
        get => Model.BoxUnpackThreshold;
        set => Model.BoxUnpackThreshold = value;
    }

    /// <summary>The job phase, for tests.</summary>
    public RestockerPhase Phase => Model.Phase;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        Visible = false;
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _figure = GetNodeOrNull<HumanFigure>("Figure");
        Model.World = new RestockerWorld(this, GetNode<Node3D>("Hand"), GetNode<NavigationAgent3D>("Agent"));
        _services.Get<IStaffService>(staff =>
        {
            _staff = staff;
            Model.Staff = staff;
            staff.Changed += RefreshVisible;
            RefreshVisible();
        });
        _services.Get<IShopDayService>(day => Model.Day = day);
    }

    public override void _ExitTree()
    {
        if (_staff != null)
            _staff.Changed -= RefreshVisible;
    }

    public override void _PhysicsProcess(double delta)
    {
        Step(delta);
        _figure?.Follow(this, Velocity, delta);
    }

    /// <summary>Advances the restocker by one physics step. Public so tests can drive it by hand.</summary>
    public void Step(double delta)
    {
        // The figure walks by Velocity, so it holds only this step's walk; the world sets it when it moves.
        Velocity = Vector3.Zero;
        Model.Advance(delta);
    }

    private void RefreshVisible()
    {
        Visible = Model.Hired;
        if (!Model.Hired)
            Model.StandDown();
    }
}
