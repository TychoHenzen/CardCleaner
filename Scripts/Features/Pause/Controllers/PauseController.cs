using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Pause.Models;
using CardCleaner.Scripts.Features.SaveSlots.Services;
using Godot;

namespace CardCleaner.Scripts.Features.Pause.Controllers;

public partial class PauseController : Node, IDependent
{
    private Control _pauseMenuRoot = null!;
    private ICursorOwner? _cursor;
    private ISaveGameCommand? _saveGame;
    private Label? _saveStatusLabel;
    private Control? _optionsMenu;
    private IServiceResolver? _services;
    private readonly IPauseModel _model = PauseModels.Create();
    private bool _wasPaused;

    private const string MainMenuScenePath = "res://Scenes/UI/MainMenu.tscn";

    [Export] public CanvasLayer PauseMenuLayer = null!;
    [Export] public CanvasLayer? UILayer;

    /// <summary>
    ///     Changes the scene when the player quits to the main menu. Set it before the node enters the tree to replace
    ///     the default; _Ready keeps a value that is already set and otherwise uses the tree's ChangeSceneToFile.
    /// </summary>
    public Action<string>? ChangeScene;

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        // Always run so we can unpause via input
        ProcessMode = ProcessModeEnum.Always;
        ChangeScene ??= path => GetTree().ChangeSceneToFile(path);

        // Cache and hide the pause menu
        _pauseMenuRoot = PauseMenuLayer.GetNode<Control>("Panel");
        _pauseMenuRoot.Visible = false;
        _pauseMenuRoot.SetProcessMode(ProcessModeEnum.WhenPaused);
        PauseMenuLayer.GetNode<Button>("Panel/ResumeButton").Pressed += _model.Unpause;

        // The Save button and its status line are optional: a menu without them still pauses and resumes
        _saveStatusLabel = PauseMenuLayer.GetNodeOrNull<Label>("Panel/SaveStatusLabel");
        if (PauseMenuLayer.GetNodeOrNull<Button>("Panel/SaveButton") is { } saveButton)
            saveButton.Pressed += OnSavePressed;

        // The options screen and Quit to menu are optional too; a menu without them still pauses and resumes.
        // The options screen is a child of the menu, hidden until Options opens it and closed by its Back button.
        _optionsMenu = PauseMenuLayer.GetNodeOrNull<Control>("OptionsMenu");
        if (_optionsMenu != null)
        {
            _optionsMenu.SetProcessMode(ProcessModeEnum.WhenPaused);
            _optionsMenu.Visible = false;
            _optionsMenu.Connect("Closed", Callable.From(() => _model.CloseOptions()));
            if (PauseMenuLayer.GetNodeOrNull<Button>("Panel/OptionsButton") is { } optionsButton)
                optionsButton.Pressed += _model.OpenOptions;
        }

        if (PauseMenuLayer.GetNodeOrNull<Button>("Panel/QuitToMenuButton") is { } quitButton)
            quitButton.Pressed += OnQuitToMenuPressed;

        // The model starts with the menu hidden and the in-game UI visible
        _model.Changed += Apply;
        Apply();

        if (_services == null)
        {
            ILog.Error("PauseController was not injected");
            return;
        }

        _services.Get<ICursorOwner>(cursor =>
        {
            _cursor = cursor;
            _model.Attach(_cursor, _saveGame);
        });
        _services.Get<ISaveGameCommand>(saveGame =>
        {
            _saveGame = saveGame;
            _model.Attach(_cursor, _saveGame);
        });
    }

    private void OnSavePressed() => _model.SavePressed();

    private void OnQuitToMenuPressed()
    {
        if (_model.QuitToMenuPressed())
            ChangeScene!(MainMenuScenePath);
    }

    /// <summary>Copies what the model says onto the tree and the controls.</summary>
    private void Apply()
    {
        // The tree is touched only when the pause state moves, so a pause set from elsewhere survives other changes
        if (_model.Paused != _wasPaused)
            GetTree().Paused = _model.Paused;
        _wasPaused = _model.Paused;
        _pauseMenuRoot.Visible = _model.MenuVisible;
        if (_optionsMenu != null)
            _optionsMenu.Visible = _model.OptionsVisible;
        if (UILayer != null)
            UILayer.Visible = _model.HudVisible;
        if (_saveStatusLabel != null && _model.SaveStatus != null)
            _saveStatusLabel.Text = _model.SaveStatus;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
            _model.EscapePressed(GetTree().Paused);
    }
}
