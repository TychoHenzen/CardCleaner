using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Utilities;
using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Controllers;

/// <summary>
///     Casts the camera's centre ray for the player's aim (<see cref="IAimModel{T}" />) and carries the aim out on the
///     nodes. A target the <see cref="Router" /> claims (an item the hand can move) is judged, prompted and clicked
///     through the router's one plan, aimed at the point the ray hit; any other target through its own members. A left
///     click with nothing to use asks the router what it does then.
/// </summary>
public partial class InteractionSystem : Node3D, IDependent, IAimProbe<IInteractable>
{
    private const float DefaultRayLength = 100f;
    private const uint DefaultInteractableCollisionMask = 6; // Layer 2 (cards) + Layer 3 (buttons)

    /// <summary>Seconds between target scans (20 Hz). A click only reaches what the last scan picked.</summary>
    public const float RaycastInterval = 0.05f;

    private IInputService? _inputService;
    private IServiceResolver? _services;
    private IAimModel<IInteractable>? _model;

    // One query for every scan. A new query per scan left a finalizable wrapper behind 20 times a game second, and
    // Godot listed thousands of them as leaked when it shut down.
    private readonly PhysicsRayQueryParameters3D _ray = new() { CollideWithBodies = true, CollideWithAreas = false };

    [Export] public Camera3D? Camera { get; set; }
    [Export] public float RayLength { get; set; } = DefaultRayLength;
    [Export] public uint InteractableCollisionMask { get; set; } = DefaultInteractableCollisionMask;

    /// <summary>
    ///     The player's hand router, which decides clicks on the items it claims. Set by the router itself.
    /// </summary>
    public IClickRouter? Router { get; set; }

    /// <summary>Which interactable is aimed at and what a click does, judged on this node's answers.</summary>
    internal IAimModel<IInteractable> Model => _model ??= AimModels.Create<IInteractable>(this, RaycastInterval);

    /// <summary>The interactable a click would use now, or null.</summary>
    public IInteractable? Target => Model.Target;

    /// <summary>Where the last scan's ray met the target, in world space.</summary>
    public Vector3 AimPoint => Model.AimPoint;

    /// <summary>What a click on the target does now, or empty while there is no target.</summary>
    public string Prompt => Model.Prompt;

    /// <summary>The click that does what <see cref="Prompt" /> says.</summary>
    public string PromptKey => Model.PromptKey;

    public void Inject(IServiceResolver services) => _services = services;

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(RayLength) => true,
            nameof(InteractableCollisionMask) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(RayLength) => DefaultRayLength,
            nameof(InteractableCollisionMask) => DefaultInteractableCollisionMask,
            _ => base._PropertyGetRevert(property)
        };
    }

    public override void _Ready()
    {
        if (NodeExports.ExportCheck(Camera, nameof(Camera), this))
            return;

        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IInputService>(input =>
        {
            _inputService = input;
            _inputService.RegisterAction(this, "interact", MouseButton.Left, OnInteractPressed);
        });
    }

    public override void _ExitTree()
    {
        _inputService?.UnregisterAllActions(this);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Model.ScanDue((float)delta))
            return;

        var hit = PerformRaycast();
        Model.Scan(hit is { } met ? FindInteractableInHierarchy(met.Body) : null, hit?.Point);
    }

    // A freed node (an opened box, a sold card) can still be the last target; it is never touched again.
    bool IAimProbe<IInteractable>.IsAlive(IInteractable target) =>
        target is not GodotObject node || IsInstanceValid(node);

    float? IAimProbe<IInteractable>.DistanceSquared(IInteractable target) =>
        Camera?.GlobalPosition.DistanceSquaredTo(target.InteractionBody.GlobalPosition);

    float IAimProbe<IInteractable>.Range(IInteractable target) => target.InteractionRange;

    bool IAimProbe<IInteractable>.Claims(IInteractable target) => Router?.Claims(target) == true;

    ClickPlan? IAimProbe<IInteractable>.PlanFor(IInteractable target, Vector3 point, bool shift) =>
        Router?.PlanFor(target, point, shift);

    ClickPlan? IAimProbe<IInteractable>.PlanForNothing() => Router?.PlanForNothing();

    bool IAimProbe<IInteractable>.CanInteract(IInteractable target) => target.CanInteract;

    string IAimProbe<IInteractable>.Prompt(IInteractable target) => target.Prompt;

    void IAimProbe<IInteractable>.Highlight(IInteractable target) => target.Highlight();

    void IAimProbe<IInteractable>.ClearHighlight(IInteractable target) => target.ClearHighlight();

    void IAimProbe<IInteractable>.Interact(IInteractable target) => target.Interact();

    // The body the camera's centre ray meets first, with the point where it meets it, or null when it meets none.
    private RayHit? PerformRaycast()
    {
        if (Camera == null)
            return null;
        var origin = Camera.GlobalTransform.Origin;
        var forward = -Camera.GlobalTransform.Basis.Z;

        _ray.From = origin;
        _ray.To = origin + forward * RayLength;
        _ray.CollisionMask = InteractableCollisionMask;
        var result = GetWorld3D().DirectSpaceState.IntersectRay(_ray);
        if (result.Count == 0 || result["collider"].Obj is not Node3D body)
            return null;

        return new RayHit(body, result["position"].AsVector3());
    }

    private static IInteractable? FindInteractableInHierarchy(Node3D startNode)
    {
        var current = startNode;
        while (current != null)
        {
            if (current is IInteractable interactable)
                return interactable;
            current = current.GetParent() as Node3D;
        }

        return null;
    }

    private void OnInteractPressed(MouseActionArgs args) => Model.Click(args.Pressed, args.Shift);

    private readonly record struct RayHit(Node3D Body, Vector3 Point);
}
