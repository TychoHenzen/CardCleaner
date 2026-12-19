namespace CardCleaner.Scripts.Core.Services;

/// <summary>A physics ray hit: which collision object and which of its shapes the ray struck.</summary>
public readonly record struct SightHit(ulong Body, int Shape);
