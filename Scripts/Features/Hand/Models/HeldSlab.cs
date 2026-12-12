namespace CardCleaner.Scripts.Features.Hand.Models;

/// <summary>
///     How far a held item reaches along the axis its face looks out on, which points at the camera in the hand's fan:
///     <paramref name="Behind" /> behind its origin to its back and <paramref name="Ahead" /> in front of it to its
///     face. A card's origin is its middle; a booster pack's is the middle of its base, so it reaches only ahead.
/// </summary>
public readonly record struct HeldSlab(float Behind, float Ahead);
