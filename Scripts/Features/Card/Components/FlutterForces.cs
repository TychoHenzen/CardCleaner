using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>What a falling card feels in one physics step: the drag and lift forces and the flutter torque.</summary>
public readonly record struct FlutterForces(Vector3 Drag, Vector3 Lift, Vector3 Torque);
