using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Signage;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The shop sign. Interacting opens the shop when it is closed and closes it (charging the day's bills)
///     when it is open. Its board lights up OPEN or CLOSED, as a shop's door sign does. The state and the click are
///     its <see cref="Model" />; the sign paints the board.
/// </summary>
public partial class ShopSign : StaticBody3D, IInteractable, IDependent
{
    private const float DefaultInteractionRange = 4.5f;
    private const uint InteractableLayerBit = 4; // Layer 3, in the InteractionSystem mask

    private IShopSignPresenter? _model;
    private IServiceResolver? _services;

    /// <summary>The lit board that shows whether the shop is open.</summary>
    [Export]
    public SignBoard? Board { get; set; }

    [Export]
    public Node3D? HighlightMesh { get; set; }

    [Export]
    public float InteractionRange { get; set; } = DefaultInteractionRange;

    /// <summary>The sign's state and the day it follows; tests assign the day here.</summary>
    public IShopSignPresenter Model => _model ??= CreateModel();

    public bool CanInteract => true;

    public Node3D InteractionBody => this;

    public string Prompt => Model.Prompt;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        CollisionLayer |= InteractableLayerBit;
        ClearHighlight();
        if (_services != null)
            Model.Resolve(_services);
        else if (Model.DayService == null)
            ILog.Error($"{Name} was not injected");

        ShowState();
    }

    public override void _EnterTree()
    {
        // A sign that leaves and re-enters the tree must listen again and show the current state.
        Model.Attach();
        ShowState();
    }

    public override void _ExitTree() => Model.Detach();

    public void Interact() => Model.Interact();

    public void Highlight()
    {
        if (HighlightMesh != null)
            HighlightMesh.Visible = true;
    }

    public void ClearHighlight()
    {
        if (HighlightMesh != null)
            HighlightMesh.Visible = false;
    }

    private IShopSignPresenter CreateModel()
    {
        var model = ShopDayScreens.Sign();
        model.Changed += ShowState;
        return model;
    }

    private void ShowState()
    {
        if (Board == null)
            return;
        Board.Text = Model.BoardText;
        Board.TextColor = Model.BoardColour;
    }
}
