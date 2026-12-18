using System;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Services;

/// <summary>
///     Orchestrates player safety resets by coordinating between position tracker and player controller.
///     Includes cooldown to prevent reset spam.
/// </summary>
public partial class PlayerResetService : Node, IPlayerResetService, IDependent
{
    private readonly IPlayerResetPolicy _policy = PlayerResetPolicies.Create();
    private PlayerController? _playerController;

    private ISafePositionTracker? _positionTracker;
    private IServiceResolver? _services;

    public event Action? PlayerReset;

    public bool IsOnCooldown => _policy.IsOnCooldown;

    public bool ResetPlayerToSafety()
    {
        var target = _policy.Plan(EnsurePlayerController, _positionTracker);
        if (target == null)
            return false;

        _playerController!.ResetToPosition(target.Value);
        _policy.Started(target.Value);
        PlayerReset?.Invoke();

        return true;
    }

    public void Inject(IServiceResolver services) => _services = services;

    public override void _Ready()
    {
        if (_services == null)
        {
            ILog.Error($"{Name} was not injected");
            return;
        }

        _services.Get<ISafePositionTracker>(tracker => _positionTracker = tracker);
    }

    public override void _Process(double delta) => _policy.Tick((float)delta);

    /// <summary>Lazy-finds the player controller, and finds it again once a scene change has freed the old one.</summary>
    private bool EnsurePlayerController()
    {
        if (!IsInstanceValid(_playerController))
            _playerController = FindPlayerController();
        return _playerController != null;
    }

    private PlayerController? FindPlayerController()
    {
        var playerNode = GetTree().GetFirstNodeInGroup("player");
        return playerNode as PlayerController;
    }
}
