namespace CardCleaner.Scripts.Features.Player.Models;

/// <summary>A mouse move as the player sees it: how far the body turns and where the head now points.</summary>
public readonly record struct LookTurn(float YawRadians, float PitchDegrees);
