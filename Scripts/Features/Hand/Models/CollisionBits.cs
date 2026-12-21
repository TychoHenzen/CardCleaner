namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>The collision layer and mask of a body.</summary>
public readonly record struct CollisionBits(uint Layer, uint Mask);
