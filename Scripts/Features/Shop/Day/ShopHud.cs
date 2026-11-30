using CardCleaner.Scripts.Core.Interfaces;
using Godot;
using CardCleaner.Scripts.Features.Shop.Progression;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The shop's corner HUD: the balance, the day number, the clock face and the shop level bar. It never takes
///     mouse input. What the lines say and when they change is its <see cref="Model" />.
/// </summary>
public partial class ShopHud : Control, IDependent
{
    private const int MarginPixels = 16;
    private const int BackingPadding = 10;
    private const int BackingCorner = 6;
    private static readonly Color BackingColour = new(0.05f, 0.06f, 0.08f, 0.6f);

    private IShopHudPresenter? _model;
    private IServiceResolver? _services;

    public Label? MoneyLabel { get; private set; }

    public Label? DayLabel { get; private set; }

    public Label? TimeLabel { get; private set; }

    public LevelBar? LevelBar { get; private set; }

    /// <summary>The lines and the services they follow; tests assign the services here.</summary>
    public IShopHudPresenter Model => _model ??= CreateModel();

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        // A dark backing keeps the white text readable against the lit ceiling.
        var backing = new PanelContainer
        {
            Name = "Backing",
            Position = new Vector2(MarginPixels, MarginPixels),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        backing.AddThemeStyleboxOverride("panel", BackingStyle());
        AddChild(backing);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        backing.AddChild(box);

        MoneyLabel = new Label { Name = "MoneyLabel", MouseFilter = MouseFilterEnum.Ignore };
        DayLabel = new Label { Name = "DayLabel", MouseFilter = MouseFilterEnum.Ignore };
        TimeLabel = new Label { Name = "TimeLabel", MouseFilter = MouseFilterEnum.Ignore };
        box.AddChild(MoneyLabel);
        box.AddChild(DayLabel);
        box.AddChild(TimeLabel);
        var levelBar = new LevelBar { Name = "LevelBar" };
        LevelBar = levelBar;
        box.AddChild(levelBar);

        if (_services != null)
        {
            Model.Resolve(_services);
            _services.Get<IShopProgression>(progression => levelBar.Progression ??= progression);
        }

        ShowLines();
    }

    // A HUD that leaves and re-enters the tree must listen again and show the current lines.
    public override void _EnterTree()
    {
        Model.Attach();
        ShowLines();
    }

    public override void _ExitTree() => Model.Detach();

    private IShopHudPresenter CreateModel()
    {
        var model = ShopDayScreens.Hud();
        model.Changed += ShowLines;
        return model;
    }

    private static StyleBoxFlat BackingStyle()
    {
        var style = new StyleBoxFlat { BgColor = BackingColour };
        style.SetCornerRadiusAll(BackingCorner);
        style.SetContentMarginAll(BackingPadding);
        return style;
    }

    private void ShowLines()
    {
        if (MoneyLabel == null || DayLabel == null || TimeLabel == null)
            return;
        MoneyLabel.Text = Model.MoneyText;
        DayLabel.Text = Model.DayText;
        TimeLabel.Text = Model.TimeText;
    }
}
