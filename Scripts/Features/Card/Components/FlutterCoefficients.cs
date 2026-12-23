namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>The aerodynamic settings of a <see cref="FlutterCard" />.</summary>
public readonly record struct FlutterCoefficients(
    float AirDensity, float DragCoeff, float LiftCoeff, float FlutterPitch, float FlutterTwist);
