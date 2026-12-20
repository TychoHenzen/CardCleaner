using System;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Card.Controllers;

/// <summary>
///     How strongly the player's spotlight lights a card for the blacklight effect, from 0 (dark) to 1: the card must
///     be within range and inside the cone, and is lit more the nearer it is and the nearer the cone's axis.
/// </summary>
public static class BlacklightExposure
{
    /// <summary>The exposure of a card at <paramref name="cardPosition" /> to a spotlight.</summary>
    /// <param name="lightPosition">Where the spotlight is.</param>
    /// <param name="lightForward">The direction it shines in.</param>
    /// <param name="spotAngleDegrees">The half angle of its cone.</param>
    /// <param name="lightEnergy">Its brightness, which scales the result.</param>
    /// <param name="cardPosition">Where the card is.</param>
    /// <param name="range">How far the blacklight reaches.</param>
    public static float Of(Vector3 lightPosition, Vector3 lightForward, float spotAngleDegrees, float lightEnergy,
        Vector3 cardPosition, float range)
    {
        var distance = lightPosition.DistanceTo(cardPosition);
        if (distance > range) return 0.0f;

        var distanceFactor = 1.0f - distance / range;

        var toCard = (cardPosition - lightPosition).Normalized();
        var angle = lightForward.Dot(toCard);
        var coneEdge = MathF.Cos(CoreMath.DegToRad(spotAngleDegrees));

        if (angle < coneEdge) return 0.0f;

        var angleFactor = (angle - coneEdge) / (1.0f - coneEdge);
        return CoreMath.Clamp(distanceFactor * angleFactor * lightEnergy, 0.0f, 1.0f);
    }
}
