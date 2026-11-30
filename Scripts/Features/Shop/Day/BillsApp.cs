using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Day;

/// <summary>
///     The Bills app on the backoffice PC. It lists the bill lines of the current day from
///     <see cref="IDailyBillBook" />, with their total. Its <see cref="Model" /> builds the page and refreshes it when
///     the shop opens, restores or closes; the app refreshes it when it is shown, and rebuilds its rows each time.
/// </summary>
public partial class BillsApp : Control, IDependent
{
    private IServiceResolver? _services;
    private IBillsPresenter? _model;
    private VBoxContainer _rows = null!;
    private Label _dayLabel = null!;
    private Label _emptyLabel = null!;
    private Label _totalLabel = null!;
    private bool _layoutBuilt;

    /// <summary>The page and the services it reads.</summary>
    public IBillsPresenter Model => _model ??= CreateModel();

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        Visible = false;
        EnsureLayout();
        VisibilityChanged += OnVisibilityChanged;

        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        Model.Resolve(_services);
    }

    // The page listens only while the app is in the tree (see StockApp).
    public override void _EnterTree() => Model.Attach();

    public override void _ExitTree() => Model.Detach();

    internal int RowCount
    {
        get
        {
            EnsureLayout();
            return _rows.GetChildCount();
        }
    }

    internal string DayText
    {
        get
        {
            EnsureLayout();
            return _dayLabel.Text;
        }
    }

    private IBillsPresenter CreateModel()
    {
        var model = ShopDayScreens.Bills();
        model.Changed += ShowPage;
        return model;
    }

    private void OnVisibilityChanged()
    {
        if (Visible)
            Model.Refresh();
    }

    private void ShowPage()
    {
        EnsureLayout();
        _dayLabel.Text = Model.Title;
        ClearRows();
        foreach (var (name, amount) in Model.Rows)
            _rows.AddChild(BuildRow(name, amount));

        _emptyLabel.Text = Model.EmptyText;
        _emptyLabel.Visible = _emptyLabel.Text.Length > 0;
        _totalLabel.Text = Model.TotalText;
        _totalLabel.Visible = _totalLabel.Text.Length > 0;
    }

    private void ClearRows()
    {
        // Free() detaches the row and frees it at once, so no detached node waits for a frame as an orphan.
        // Refresh is never raised by a row's own signal, so freeing here is safe.
        foreach (var child in _rows.GetChildren())
            child.Free();
    }

    private static HBoxContainer BuildRow(string name, string amount)
    {
        var row = new HBoxContainer();
        row.AddChild(new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        row.AddChild(new Label { Text = amount });
        return row;
    }

    // The desktop can populate or query this app before its own _Ready has run, so every entry point builds
    // the layout on first use. This is a deliberate design, not a guess.
    private void EnsureLayout()
    {
        if (_layoutBuilt)
            return;
        _layoutBuilt = true;

        var column = new VBoxContainer();
        column.SetAnchorsPreset(LayoutPreset.FullRect);
        _dayLabel = new Label();
        _rows = new VBoxContainer();
        _emptyLabel = new Label();
        _totalLabel = new Label();
        column.AddChild(_dayLabel);
        column.AddChild(_rows);
        column.AddChild(_emptyLabel);
        column.AddChild(_totalLabel);
        AddChild(column);
    }
}
