using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;
using CardCleaner.Scripts.Features.Shop.Screens;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The end-of-day report. Its <see cref="Model" /> shows it when the shop closes and holds the cursor until the
///     player presses Continue; the panel lists the takings, the bills settled and the complaints, and holds the
///     player's controls for as long.
/// </summary>
public partial class DayReportPanel : Control, IDependent
{
    private const string PlayerGroup = "player";
    private const float PanelWidth = 420f;
    private const int Padding = 20;
    private const int RowGap = 10;
    private const int ColumnGap = 32;
    private const int TitleFontSize = 28;

    private IDayReportPresenter? _model;
    private IServiceResolver? _services;
    private PlayerController? _player;

    public Label? TitleLabel { get; private set; }

    /// <summary>Two columns: a label and its signed amount per row (<see cref="DayReportSheet.Figures" />).</summary>
    public GridContainer? FiguresGrid { get; private set; }

    /// <summary>One label per complaint line (<see cref="DayReportSheet.Complaints" />).</summary>
    public VBoxContainer? ComplaintsBox { get; private set; }

    public Button? ContinueButton { get; private set; }

    /// <summary>The report shown, the day it follows and the cursor it holds; tests assign the services here.</summary>
    public IDayReportPresenter Model => _model ??= CreateModel();

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        BuildPanel();
        Visible = false;

        if (_services != null)
            Model.Resolve(_services);
    }

    public override void _EnterTree() => Model.Attach();

    public override void _ExitTree() => Model.Detach();

    private IDayReportPresenter CreateModel()
    {
        var model = ShopDayScreens.Report();
        model.Showing += OnShowing;
        model.Released += OnReleased;
        return model;
    }

    // Raised before the report takes the cursor. Closing time can come while the PC or the payment screen is open:
    // the PC overlay draws above this report and takes every click, and each screen gives the player's controls back
    // as it closes, so they close first.
    private void OnShowing()
    {
        Fill();
        if (IsInsideTree())
        {
            foreach (var screen in GetTree().GetNodesInGroup(IModalScreen.GroupName).OfType<IModalScreen>())
                screen.Close();
        }

        Visible = true;
        if (!IsInsideTree())
            return;
        _player = GetTree().GetFirstNodeInGroup(PlayerGroup) as PlayerController;
        if (_player != null)
            _player.ControlEnabled = false;
    }

    private void OnReleased()
    {
        Visible = Model.IsShown;
        if (_player != null && GodotObject.IsInstanceValid(_player))
            _player.ControlEnabled = true;
        _player = null;
    }

    // The panel sizes itself to its rows, centred on the screen, so a long bill list or many complaints never
    // spill out of it.
    private void BuildPanel()
    {
        var box = ScreenPanel.AddTo(this, PanelWidth, Padding);
        box.AddThemeConstantOverride("separation", RowGap);

        TitleLabel = new Label { Name = "Title", HorizontalAlignment = HorizontalAlignment.Center };
        TitleLabel.AddThemeFontSizeOverride("font_size", TitleFontSize);
        box.AddChild(TitleLabel);
        box.AddChild(new HSeparator());

        FiguresGrid = new GridContainer { Name = "Figures", Columns = 2 };
        FiguresGrid.AddThemeConstantOverride("h_separation", ColumnGap);
        box.AddChild(FiguresGrid);
        box.AddChild(new HSeparator());

        box.AddChild(new Label { Text = "Customer complaints" });
        ComplaintsBox = new VBoxContainer { Name = "Complaints" };
        box.AddChild(ComplaintsBox);

        ContinueButton = new Button { Name = "ContinueButton", Text = "Continue" };
        ContinueButton.Pressed += Model.Dismiss;
        box.AddChild(ContinueButton);
    }

    private void Fill()
    {
        if (TitleLabel == null || FiguresGrid == null || ComplaintsBox == null)
            return;

        TitleLabel.Text = Model.Title;
        Clear(FiguresGrid);
        foreach (var (label, value) in Model.Figures)
        {
            FiguresGrid.AddChild(new Label { Text = label, SizeFlagsHorizontal = SizeFlags.ExpandFill });
            FiguresGrid.AddChild(new Label { Text = value, HorizontalAlignment = HorizontalAlignment.Right });
        }

        Clear(ComplaintsBox);
        foreach (var line in Model.Complaints)
            ComplaintsBox.AddChild(new Label { Text = line });
    }

    // The rows are plain labels that nothing else holds or listens to, so they go at once, not at the end of the
    // frame: no old row waits outside the tree after a second report.
    private static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
            child.Free();
    }
}
