namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The random scatter of one physics step, each as a fraction to add to 1: the drag and lift (within
///     <see cref="FlutterPhysics.ForceNoise" />) and the twist and pitch (within
///     <see cref="FlutterPhysics.FlutterNoise" />).
/// </summary>
public readonly record struct FlutterNoise(float Drag, float Lift, float Twist, float Pitch);
