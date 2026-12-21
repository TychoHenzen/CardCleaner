using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

public partial class FlutterCard : Node, IPhysicsComponent
{
    // Default values for exported properties
    private const float DefaultAirDensity = 1.0f;
    private const float DefaultDragCoeff = 0.5f;
    private const float DefaultFlutterPitch = 0.05f;
    private const float DefaultFlutterTwist = 0.1f;
    private const float DefaultLiftCoeff = 0.2f;
    private float _flipPhase;

    // RNG and phase offsets for two flutter modes
    private RandomNumberGenerator _rng = null!;
    private float _twistPhase;

    [Export] public float AirDensity = DefaultAirDensity;

    // Aerodynamic coefficients
    [Export] public float DragCoeff = DefaultDragCoeff;
    [Export] public float FlutterPitch = DefaultFlutterPitch; // flip around side
    [Export] public float FlutterTwist = DefaultFlutterTwist; // twist around normal
    [Export] public float LiftCoeff = DefaultLiftCoeff;

    public void Setup(Node cardRoot)
    {
        _rng = new RandomNumberGenerator();
        _rng.Seed = (uint)GetInstanceId();

        // Different starting points for each flutter mode
        _twistPhase = _rng.RandfRange(0, FlutterPhysics.PhaseRange);
        _flipPhase = _rng.RandfRange(0, FlutterPhysics.PhaseRange);
    }

    public void IntegrateForces(PhysicsDirectBodyState3D state)
    {
        var v = state.LinearVelocity;
        if (!FlutterPhysics.IsMoving(v))
            return;

        var noise = new FlutterNoise(
            _rng.RandfRange(-FlutterPhysics.ForceNoise, FlutterPhysics.ForceNoise),
            _rng.RandfRange(-FlutterPhysics.ForceNoise, FlutterPhysics.ForceNoise),
            _rng.RandfRange(-FlutterPhysics.FlutterNoise, FlutterPhysics.FlutterNoise),
            _rng.RandfRange(-FlutterPhysics.FlutterNoise, FlutterPhysics.FlutterNoise));
        var forces = FlutterPhysics.Forces(v, -state.Transform.Basis.X, Time.GetTicksMsec() / 1000f, _twistPhase,
            _flipPhase, new FlutterCoefficients(AirDensity, DragCoeff, LiftCoeff, FlutterPitch, FlutterTwist), noise);

        state.ApplyForce(forces.Drag, Vector3.Zero);
        state.ApplyForce(forces.Lift, Vector3.Zero);
        state.ApplyTorque(forces.Torque);
    }

    public void PhysicsProcess(double delta)
    {
        //no-op
    }

    public override bool _PropertyCanRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(AirDensity) => true,
            nameof(DragCoeff) => true,
            nameof(FlutterPitch) => true,
            nameof(FlutterTwist) => true,
            nameof(LiftCoeff) => true,
            _ => base._PropertyCanRevert(property)
        };
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return property.ToString() switch
        {
            nameof(AirDensity) => DefaultAirDensity,
            nameof(DragCoeff) => DefaultDragCoeff,
            nameof(FlutterPitch) => DefaultFlutterPitch,
            nameof(FlutterTwist) => DefaultFlutterTwist,
            nameof(LiftCoeff) => DefaultLiftCoeff,
            _ => base._PropertyGetRevert(property)
        };
    }
}
