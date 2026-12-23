using CardCleaner.Scripts.Features.Player.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Player.Controllers;

/// <summary>
/// Paints the player spotlight with what its <see cref="IPlayerLight" /> says.
/// </summary>
internal sealed class PlayerLightController
{
    private readonly SpotLight3D? _spotlight;

    internal PlayerLightController(SpotLight3D? spotlight)
    {
        _spotlight = spotlight;
        Model.Changed += Apply;
    }

    /// <summary>The mode, intensity and colour of the light.</summary>
    internal IPlayerLight Model { get; } = PlayerLights.Create();

    internal void Configure()
    {
        if (_spotlight == null)
            return;

        _spotlight.SpotAngle = PlayerLights.SpotAngle;
        _spotlight.SpotRange = PlayerLights.SpotRange;
        Apply();
    }

    internal void Apply()
    {
        if (_spotlight == null || Model.Look is not { } look) return;

        _spotlight.Visible = look.Lit;
        if (!look.Lit) return;
        _spotlight.LightColor = look.Color;
        _spotlight.LightEnergy = look.Energy;
    }
}
