using System;
using CardCleaner.Scripts.Core.Data;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Numerics;
using CardCleaner.Scripts.Features.Player.Controllers;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

internal sealed class PlayerMotion : IPlayerMotion
{
    private const float SafePositionRecordInterval = 1.0f; // Record safe position every 1 second
    private const float MovingThreshold = 0.01f; // Squared length of the walk input that counts as trying to move

    private readonly StuckDetector _stuckDetector = new();
    private IGameSettings? _settings;
    private ISafePositionTracker? _safePositions;
    private IPlayerResetService? _resetService;
    private float _timeSinceLastSafeRecord;

    public bool ControlEnabled { get; set; } = true;

    public float PitchDegrees { get; set; }

    public int ResetCount { get; private set; }

    public void UseSettings(IGameSettings settings) => _settings = settings;

    public void UseSafePositions(ISafePositionTracker tracker, Vector3 spawn)
    {
        _safePositions = tracker;
        tracker.SetSpawnPosition(spawn);
        tracker.RecordSafePosition(spawn);
    }

    public void UseResetService(IPlayerResetService resetService) => _resetService = resetService;

    public Action WhenControlled(Action action) => () =>
    {
        if (ControlEnabled)
            action();
    };

    public LookTurn? Look(Vector2 mouseDelta)
    {
        if (_settings == null || !ControlEnabled)
            return null;

        var yawDegrees = -mouseDelta.X * _settings.MouseSensitivity;
        var pitchSign = _settings.InvertY ? -1f : 1f;
        PitchDegrees = CoreMath.Clamp(PitchDegrees - mouseDelta.Y * _settings.MouseSensitivity * pitchSign,
            _settings.MinPitch, _settings.MaxPitch);
        return new LookTurn(CoreMath.DegToRad(yawDegrees), PitchDegrees);
    }

    public WalkOrder? Walk(in WalkInput input)
    {
        if (_settings == null)
            return null;

        var stick = ControlEnabled
            ? new Vector2(input.Right - input.Left, input.Down - input.Up).Normalized()
            : Vector2.Zero;

        var velocity = input.Velocity;
        var direction = input.Facing.X * stick.X + input.Facing.Z * stick.Y;
        velocity.X = direction.X * _settings.MovementSpeed;
        velocity.Z = direction.Z * _settings.MovementSpeed;

        if (ControlEnabled && input.OnFloor && input.JumpPressed)
            velocity.Y = _settings.JumpVelocity;

        velocity.Y -= input.Gravity * input.Delta;

        return new WalkOrder(velocity, stick.LengthSquared() > MovingThreshold);
    }

    public void RecordSafePosition(Vector3 position, bool onFloor, float delta)
    {
        if (_safePositions == null || !onFloor)
            return;

        _timeSinceLastSafeRecord += delta;
        if (_timeSinceLastSafeRecord < SafePositionRecordInterval)
            return;

        _safePositions.RecordSafePosition(position);
        _timeSinceLastSafeRecord = 0f;
    }

    public void CheckFall(Vector3 position)
    {
        if (!WorldLimits.HasFallen(position.Y))
            return;

        Rescue($"Player fell out of bounds (Y={position.Y:F1}), triggering safety reset");
    }

    public void CheckStuck(Vector3 position, float delta, bool tryingToMove)
    {
        if (!_stuckDetector.Update(position, delta, tryingToMove))
            return;

        Rescue("Player appears stuck (minimal movement despite input), triggering safety reset");
    }

    public void RequestReset()
    {
        if (_resetService == null)
        {
            ILog.Warning("Player reset service not available");
            return;
        }

        ILog.Print("Manual reset requested by player (R key)");
        _resetService.ResetPlayerToSafety();
    }

    public void Teleported(Vector3 position)
    {
        _stuckDetector.Teleported();
        ResetCount++;
        ILog.Print($"Player reset to position: {position}");
    }

    private void Rescue(string reason)
    {
        if (_resetService == null || _resetService.IsOnCooldown)
            return;

        ILog.Warning(reason);
        _resetService.ResetPlayerToSafety();
    }
}
