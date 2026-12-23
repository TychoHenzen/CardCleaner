using System;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Models;

internal sealed class PlayerLight : IPlayerLight
{
    private const float IntensityStep = 0.2f;
    private const float MinIntensity = 0.1f;
    private const float MaxIntensity = 5.0f;
    private static readonly Color BlacklightColor = new(0.4f, 0.2f, 1.0f); // UV purple
    private static readonly Color FlashlightColor = new(1.0f, 0.95f, 0.8f); // Warm white

    private IGameSettings? _settings;

    public event Action? Changed;

    public LightLook? Look => _settings?.CurrentLightMode switch
    {
        null => null,
        LightMode.Blacklight => new LightLook(true, BlacklightColor, _settings.LightIntensity),
        LightMode.Flashlight => new LightLook(true, FlashlightColor, _settings.LightIntensity),
        _ => new LightLook(false, default, 0f)
    };

    public void UseSettings(IGameSettings settings) => _settings = settings;

    public void Cycle()
    {
        if (_settings == null)
            return;

        _settings.CurrentLightMode = _settings.CurrentLightMode switch
        {
            LightMode.Off => LightMode.Blacklight,
            LightMode.Blacklight => LightMode.Flashlight,
            _ => LightMode.Off
        };

        Changed?.Invoke();

        var status = _settings.CurrentLightMode switch
        {
            LightMode.Off => "OFF",
            LightMode.Blacklight => "BLACKLIGHT",
            LightMode.Flashlight => "FLASHLIGHT",
            _ => "UNKNOWN"
        };

        ILog.Print($"Light Mode: {status}");
    }

    public void Brighter() => Adjust(IntensityStep);

    public void Dimmer() => Adjust(-IntensityStep);

    private void Adjust(float delta)
    {
        if (_settings == null)
            return;
        _settings.LightIntensity = CoreMath.Clamp(_settings.LightIntensity + delta, MinIntensity, MaxIntensity);

        // Only a light that is on has to be painted again.
        if (_settings.CurrentLightMode == LightMode.Off)
        {
            ILog.Print($"Light Intensity set to: {_settings.LightIntensity:F1} (currently off)");
            return;
        }

        Changed?.Invoke();

        var mode = _settings.CurrentLightMode == LightMode.Blacklight ? "Blacklight" : "Flashlight";
        ILog.Print($"{mode} Intensity: {_settings.LightIntensity:F1}");
    }
}
