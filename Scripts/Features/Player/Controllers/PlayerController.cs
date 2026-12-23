using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Models;
using Godot;
using Saveable;

namespace CardCleaner.Scripts.Features.Player.Controllers;

public partial class PlayerController : CharacterBody3D, ISaveable, IDependent, IResetCounted
{
    private PlayerPush? _push;
    private float _gravity;
    private Node3D? _head;
    private IInputService? _inputService;
    private IServiceResolver? _services;
    private IGameSettings? _settings;
    private PlayerLightController? _light;

    /// <summary>The decisions about how the player moves, looks and gets reset.</summary>
    internal IPlayerMotion Model { get; } = PlayerMotions.Create();

    public StringName UniqueID => "player";

    /// <summary>
    ///     False while a modal UI (for example the shop PC) owns the mouse and keyboard.
    ///     Movement input, mouse look and jumping are ignored; gravity still applies.
    /// </summary>
    public bool ControlEnabled
    {
        get => Model.ControlEnabled;
        set => Model.ControlEnabled = value;
    }

    /// <summary>How many times <see cref="ResetToPosition" /> has teleported the player.</summary>
    public int ResetCount => Model.ResetCount;

    public void Inject(IServiceResolver services) => _services = services;

    public void Save(NodeSave save)
    {
        save.SetOrAddProperty("position", GlobalPosition);
        save.SetOrAddProperty("rotation", GlobalRotation);
        save.SetOrAddProperty("pitchDeg", Model.PitchDegrees);

        if (_settings != null)
        {
            save.SetOrAddProperty("lightMode", (int)_settings.CurrentLightMode);
            save.SetOrAddProperty("lightIntensity", _settings.LightIntensity);
        }
    }

    public void Load(NodeSave save)
    {
        if (save.TryGetProperty<Vector3>("position", out var pos))
            GlobalPosition = pos;

        if (save.TryGetProperty<Vector3>("rotation", out var rot))
            GlobalRotation = rot;

        if (save.TryGetProperty<float>("pitchDeg", out var pitch))
            Model.PitchDegrees = pitch;

        if (_settings != null)
        {
            if (save.TryGetProperty<int>("lightMode", out var mode))
                _settings.CurrentLightMode = (LightMode)mode;

            if (save.TryGetProperty<float>("lightIntensity", out var intensity))
                _settings.LightIntensity = intensity;
        }

        // Reapply settings after load
        CallDeferred(MethodName.ApplyLightMode);
    }

    public override void _Ready()
    {
        _head = GetNode<Node3D>("Head");
        _light = new PlayerLightController(GetNode<SpotLight3D>("Head/Camera3D/SpotLight3D"));

        _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

        ResolveServices();

        // Add to group for easy finding
        AddToGroup("player");

        ILog.Print("Controls: F = Toggle Blacklight, +/- = Adjust Intensity");
    }

    // A separate method so the setup after it in _Ready still runs when not injected.
    private void ResolveServices()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<IGameSettings>(settings =>
        {
            _settings = settings;
            Model.UseSettings(settings);
            _light?.Model.UseSettings(settings);
            _light?.Configure();
        });

        _services.Get<IInputService>(input =>
        {
            _inputService = input;
            RegisterInputActions();
        });

        _services.Get<ISafePositionTracker>(tracker => Model.UseSafePositions(tracker, GlobalPosition));
        _services.Get<IPlayerResetService>(Model.UseResetService);
    }

    private void RegisterInputActions()
    {
        if (_inputService == null) return;
        // Every keyboard action is gated by ControlEnabled so a modal screen owns the keyboard.
        _inputService.RegisterAction(this, "cycle_light", Key.F, Model.WhenControlled(() => _light?.Model.Cycle()));
        var brighter = Model.WhenControlled(() => _light?.Model.Brighter());
        _inputService.RegisterAction(this, "increase_light_intensity", Key.Plus, brighter);
        _inputService.RegisterAction(this, "decrease_light_intensity", Key.Minus,
            Model.WhenControlled(() => _light?.Model.Dimmer()));
        _inputService.RegisterAction(this, "increase_light_intensity_alt", Key.Equal, brighter);

        _inputService.RegisterAction(this, "player_reset", Key.R, Model.WhenControlled(Model.RequestReset));

        // Subscribe to mouse movement
        _inputService.MouseMoved += OnMouseMoved;

        ILog.Print("Registered light controls and mouse input");
    }

    // Made on first use, once the scene has set the player's floor angle that a pushed step puts back.
    private PlayerPush Push => _push ??= new PlayerPush(this);

    public override void _ExitTree()
    {
        _push?.Dispose();
        _push = null;
        // Clean up input registrations
        _inputService?.UnregisterAllActions(this);

        // Unsubscribe from events
        if (_inputService != null)
            _inputService.MouseMoved -= OnMouseMoved;
    }

    private void ApplyLightMode() => _light?.Apply();

    private void OnMouseMoved(Vector2 delta)
    {
        if (_head == null || Model.Look(delta) is not { } turn) return;
        RotateY(turn.YawRadians);
        _head.RotationDegrees = new Vector3(turn.PitchDegrees, 0, 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = (float)delta;
        var input = new WalkInput(
            Input.GetActionStrength("ui_left"), Input.GetActionStrength("ui_right"),
            Input.GetActionStrength("ui_up"), Input.GetActionStrength("ui_down"),
            Input.IsActionJustPressed("ui_accept"), IsOnFloor(), Transform.Basis, Velocity, _gravity, step);
        if (Model.Walk(input) is not { } walk) return;

        Velocity = Push.Walk(walk.Velocity, step);
        MoveAndSlide();

        // Each reads the position again: a reset in one moves the player before the next looks.
        Model.RecordSafePosition(GlobalPosition, IsOnFloor(), step);
        Model.CheckFall(GlobalPosition);
        Model.CheckStuck(GlobalPosition, step, walk.TryingToMove);
    }

    /// <summary>
    ///     Teleports the player to the specified position and resets movement state.
    ///     Used for safety resets when player gets stuck or falls out of bounds.
    /// </summary>
    /// <param name="position">The world position to teleport to</param>
    public void ResetToPosition(Vector3 position)
    {
        GlobalPosition = position;
        Velocity = Vector3.Zero;
        Model.Teleported(position);
    }
}
