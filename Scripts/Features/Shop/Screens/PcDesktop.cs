using System;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Screens;

/// <summary>
///     The desktop on the backoffice PC screen. The Stock, Furniture, Bills, Expansions and Staff icons open
///     the apps assigned to <see cref="StockApp" />, <see cref="FurnitureApp" />, <see cref="BillsApp" />,
///     <see cref="ExpansionsApp" /> and <see cref="StaffApp" />. An icon whose app is unassigned stays disabled.
///     An open app sits on the AppWindow frame, which covers the icons. The Home button returns to the desktop, and
///     the taskbar Close button raises <see cref="CloseRequested" />. The nodes live in the scene.
/// </summary>
public partial class PcDesktop : Control
{
    private IDesktopScreen? _screen;
    private Button _closeButton = null!;
    private Control? _window;

    /// <summary>
    ///     The app the Stock icon opens. Unassigned keeps that icon disabled.
    /// </summary>
    [Export]
    public Control? StockApp { get; set; }

    /// <summary>
    ///     The app the Furniture icon opens. Unassigned keeps that icon disabled.
    /// </summary>
    [Export]
    public Control? FurnitureApp { get; set; }

    /// <summary>
    ///     The app the Bills icon opens. Unassigned keeps that icon disabled.
    /// </summary>
    [Export]
    public Control? BillsApp { get; set; }

    /// <summary>
    ///     The app the Expansions icon opens. Unassigned keeps that icon disabled.
    /// </summary>
    [Export]
    public Control? ExpansionsApp { get; set; }

    /// <summary>
    ///     The app the Staff icon opens. Unassigned keeps that icon disabled.
    /// </summary>
    [Export]
    public Control? StaffApp { get; set; }

    /// <summary>Raised when the player presses Close on the taskbar.</summary>
    public event Action? CloseRequested;

    private IDesktopScreen Screen =>
        _screen ??= DesktopScreens.Create(DesktopScreens.Icons.Where(row => AppOf(row.App) != null).Select(row
            => row.App));

    public override void _Ready()
    {
        _closeButton = GetNode<Button>("Taskbar/CloseButton");
        _window = GetNodeOrNull<Control>("AppWindow");

        foreach (var (app, path) in DesktopScreens.Icons)
        {
            var icon = GetNode<Button>(path);
            if (!Screen.IsInstalled(app))
            {
                icon.Disabled = true;
                icon.TooltipText = DesktopScreens.NotInstalledTooltip;
                continue;
            }

            icon.Pressed += () => ShowApp(app);
        }

        _closeButton.Pressed += () => CloseRequested?.Invoke();
        GetNode<Button>("Taskbar/HomeButton").Pressed += ResetToDesktop;
    }

    /// <summary>
    ///     Hides any open app and returns the screen to the desktop.
    /// </summary>
    public void ResetToDesktop()
    {
        Screen.Reset();
        ShowOpenApp();
    }

    // CS8524 flags only enum values that have no name, and DesktopApp never holds one. With no discard arm, a named
    // app without an arm here still fails the build as CS8509.
#pragma warning disable CS8524
    private Control? AppOf(DesktopApp app) => app switch
    {
        DesktopApp.Stock => StockApp,
        DesktopApp.Bills => BillsApp,
        DesktopApp.Furniture => FurnitureApp,
        DesktopApp.Expansions => ExpansionsApp,
        DesktopApp.Staff => StaffApp
    };
#pragma warning restore CS8524

    private void ShowApp(DesktopApp app)
    {
        Screen.Open(app);
        ShowOpenApp();
    }

    private void ShowOpenApp()
    {
        if (_window != null)
            _window.Visible = Screen.WindowVisible;
        foreach (var (app, _) in DesktopScreens.Icons)
        {
            var control = AppOf(app);
            if (control != null)
                control.Visible = Screen.IsShown(app);
        }
    }
}
