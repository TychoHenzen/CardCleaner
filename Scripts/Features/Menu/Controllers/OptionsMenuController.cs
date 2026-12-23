using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Menu.Models;
using CardCleaner.Scripts.Features.Menu.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Menu.Controllers;

/// <summary>
///     The options screen's controls. What a change saves and applies is decided by <see cref="IOptionsScreen" />. The
///     controls are filled once <see cref="OptionsStore" /> and <see cref="OptionsApplier" /> are registered.
/// </summary>
public partial class OptionsMenuController : Control, IDependent
{
    [Signal]
    public delegate void ClosedEventHandler();

    // The node paths name the controls inside OptionsMenu.tscn; the scene contract test pins them.
    [Export] public NodePath SensitivityPath = new("Layout/SensitivitySlider");
    [Export] public NodePath InvertYPath = new("Layout/InvertYCheck");
    [Export] public NodePath MasterPath = new("Layout/MasterSlider");
    [Export] public NodePath MusicPath = new("Layout/MusicSlider");
    [Export] public NodePath SfxPath = new("Layout/SfxSlider");
    [Export] public NodePath FullscreenPath = new("Layout/FullscreenCheck");
    [Export] public NodePath ResolutionPath = new("Layout/ResolutionOption");
    [Export] public NodePath VsyncPath = new("Layout/VsyncCheck");
    [Export] public NodePath BackPath = new("Layout/BackButton");

    private IServiceResolver? _services;

    public void Inject(IServiceResolver services)
    {
        _services = services;
    }

    public override void _Ready()
    {
        var services = _services!;
        var screen = OptionsScreens.Create(services);
        var resolution = GetNode<OptionButton>(ResolutionPath);
        resolution.Clear();
        foreach (var label in DisplayRules.ResolutionLabels)
            resolution.AddItem(label);

        void Changed() => screen.ControlChanged(ReadControls);
        GetNode<HSlider>(SensitivityPath).ValueChanged += _ => Changed();
        GetNode<CheckButton>(InvertYPath).Toggled += _ => Changed();
        GetNode<HSlider>(MasterPath).ValueChanged += _ => Changed();
        GetNode<HSlider>(MusicPath).ValueChanged += _ => Changed();
        GetNode<HSlider>(SfxPath).ValueChanged += _ => Changed();
        GetNode<CheckButton>(FullscreenPath).Toggled += _ => Changed();
        resolution.ItemSelected += _ => Changed();
        GetNode<CheckButton>(VsyncPath).Toggled += _ => Changed();
        GetNode<Button>(BackPath).Pressed += () => EmitSignal(SignalName.Closed);

        screen.Shown += ShowOptions;
        // In the game the app scope holds both services before any scene readies, so this runs at once. A test that
        // builds the screen on an emptied container gets a screen that fills when they are registered.
        services.Get<OptionsStore>(store => services.Get<OptionsApplier>(applier =>
        {
            screen.Changed += options => applier.Apply(options, GetWindow());
            screen.Use(store);
        }));
    }

    private void ShowOptions(GameOptions options)
    {
        GetNode<HSlider>(SensitivityPath).Value = options.MouseSensitivity;
        GetNode<CheckButton>(InvertYPath).ButtonPressed = options.InvertY;
        GetNode<HSlider>(MasterPath).Value = options.MasterVolume;
        GetNode<HSlider>(MusicPath).Value = options.MusicVolume;
        GetNode<HSlider>(SfxPath).Value = options.SfxVolume;
        GetNode<CheckButton>(FullscreenPath).ButtonPressed = options.Fullscreen;
        GetNode<OptionButton>(ResolutionPath).Select(options.ResolutionIndex);
        GetNode<CheckButton>(VsyncPath).ButtonPressed = options.Vsync;
    }

    private GameOptions ReadControls() =>
        new()
        {
            MouseSensitivity = (float)GetNode<HSlider>(SensitivityPath).Value,
            InvertY = GetNode<CheckButton>(InvertYPath).ButtonPressed,
            MasterVolume = (float)GetNode<HSlider>(MasterPath).Value,
            MusicVolume = (float)GetNode<HSlider>(MusicPath).Value,
            SfxVolume = (float)GetNode<HSlider>(SfxPath).Value,
            Fullscreen = GetNode<CheckButton>(FullscreenPath).ButtonPressed,
            ResolutionIndex = GetNode<OptionButton>(ResolutionPath).Selected,
            Vsync = GetNode<CheckButton>(VsyncPath).ButtonPressed,
        };
}
