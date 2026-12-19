using CardCleaner.Scripts.Core.DependencyInjection;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Core.Data;

/// <summary>
///     Configurable game settings that can be set in the editor.
///     Add this node to a scene and configure values via Export properties.
/// </summary>
[Service(typeof(IGameSettings))]
public partial class GameSettings : Node, IGameSettings
{
    [ExportGroup("Player Movement")]
    [Export]
    public float MovementSpeed { get; set; } = GameSettingsDefaults.MovementSpeed;

    [Export] public float JumpVelocity { get; set; } = GameSettingsDefaults.JumpVelocity;

    [ExportGroup("Camera Controls")]
    [Export]
    public float MouseSensitivity { get; set; } = GameSettingsDefaults.MouseSensitivity;

    [Export] public float MinPitch { get; set; } = GameSettingsDefaults.MinPitch;
    [Export] public float MaxPitch { get; set; } = GameSettingsDefaults.MaxPitch;
    [Export] public bool InvertY { get; set; } = GameSettingsDefaults.InvertY;

    [ExportGroup("Blacklight")]
    public LightMode CurrentLightMode { get; set; } = GameSettingsDefaults.CurrentLightMode;

    public float LightIntensity { get; set; } = GameSettingsDefaults.LightIntensity;

    public override bool _PropertyCanRevert(StringName property) =>
        GameSettingsDefaults.For(property.ToString()) != null || base._PropertyCanRevert(property);

    public override Variant _PropertyGetRevert(StringName property) =>
        GameSettingsDefaults.For(property.ToString()) switch
        {
            float value => value,
            bool value => value,
            int value => value,
            _ => base._PropertyGetRevert(property)
        };
}
