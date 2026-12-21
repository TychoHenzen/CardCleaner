using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Controllers;

public partial class BlacklightController : Node, IPhysicsComponent
{
    // Default values as constants
    private const float DefaultBlacklightRange = 5.0f;

    private ShaderMaterial? _activeMaterial;

    private Node3D? _cardRoot;
    [Export] public float BlacklightRange { get; set; } = DefaultBlacklightRange;

    public void Setup(Node cardRoot) => _cardRoot = cardRoot as Node3D;

    public void IntegrateForces(PhysicsDirectBodyState3D state)
    {
        //no-op
    }

    public void PhysicsProcess(double delta)
    {
        if (Engine.IsEditorHint() || _cardRoot == null || _activeMaterial == null) return;

        var exposure = CalculateExposure(_cardRoot.GlobalPosition);
        _activeMaterial.SetShaderParameter("blacklight_exposure", exposure);
    }

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(BlacklightRange) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(BlacklightRange) => DefaultBlacklightRange,
            _ => base._PropertyGetRevert(property)
        };
    }

    public float CalculateExposure(Vector3 cardPosition)
    {
        var player = GetTree().GetFirstNodeInGroup("player");
        var spotlight = player?.GetNodeOrNull<SpotLight3D>("Head/Camera3D/SpotLight3D");

        if (spotlight is not { Visible: true }) return 0.0f;

        return BlacklightExposure.Of(spotlight.GlobalPosition, -spotlight.GlobalTransform.Basis.Z,
            spotlight.SpotAngle, spotlight.LightEnergy, cardPosition, BlacklightRange);
    }

    public void UpdateBlacklightEffect(ShaderMaterial? material)
    {
        _activeMaterial = material;
    }
}
