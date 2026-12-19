using System;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Services;

internal sealed class PlayerResetPolicy : IPlayerResetPolicy
{
    private const float ResetCooldownDuration = 2.0f;
    private float _cooldownRemaining;

    public bool IsOnCooldown => _cooldownRemaining > 0;

    public Vector3? Plan(Func<bool> findPlayer, ISafePositionTracker? tracker)
    {
        if (IsOnCooldown)
        {
            ILog.Warning("PlayerResetService: Reset on cooldown, ignoring request");
            return null;
        }

        if (!findPlayer())
        {
            ILog.Error("PlayerResetService: Cannot find player controller");
            return null;
        }

        if (tracker == null)
        {
            ILog.Error("PlayerResetService: Position tracker not available");
            return null;
        }

        // Try last safe position first, then fall back to spawn
        var target = tracker.GetLastSafePosition() ?? tracker.GetSpawnPosition();
        if (target == null)
            ILog.Error("PlayerResetService: No safe position or spawn position available");
        return target;
    }

    public void Started(Vector3 position)
    {
        _cooldownRemaining = ResetCooldownDuration;
        ILog.Print($"PlayerResetService: Player reset to {position}");
    }

    public void Tick(float seconds)
    {
        if (_cooldownRemaining > 0)
            _cooldownRemaining -= seconds;
    }
}
