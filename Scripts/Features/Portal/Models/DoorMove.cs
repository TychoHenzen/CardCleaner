namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>One move of the seam's door: how wide it ends up, whether it slides there and whether it is open.</summary>
public readonly record struct DoorMove(float ScaleX, bool Animate, bool Open);
