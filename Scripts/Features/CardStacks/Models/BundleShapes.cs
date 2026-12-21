using System;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Models;

/// <summary>The geometry of a deck's strap and of the dome a pile's collision follows.</summary>
public static class BundleShapes
{
    private const int DomeSegments = 12;
    private const float StrapWidth = 0.025f;
    private const float StrapThickness = 0.002f;

    private static readonly float[] DomeRings = [1f, 0.85f, 0.6f, 0.3f];

    /// <summary>
    ///     The two straps crossed round a deck of <paramref name="size" />: one going round it across its length, one
    ///     across its width, each standing just outside the block.
    /// </summary>
    public static (Vector3 Across, Vector3 Along) Straps(Vector3 size)
    {
        var around = size.Y + 2f * StrapThickness;
        return (new Vector3(size.X + 2f * StrapThickness, around, StrapWidth),
            new Vector3(StrapWidth, around, size.Z + 2f * StrapThickness));
    }

    /// <summary>
    ///     The points of a dome of <paramref name="radius" /> and <paramref name="height" /> standing on the origin
    ///     (half an ellipsoid), for a convex collision shape: a few rings of <see cref="DomeSegments" /> points and
    ///     the top.
    /// </summary>
    public static Vector3[] DomePoints(float radius, float height)
    {
        var points = new Vector3[DomeRings.Length * DomeSegments + 1];
        var i = 0;
        foreach (var ring in DomeRings)
        {
            var y = height * MathF.Sqrt(1f - ring * ring);
            for (var s = 0; s < DomeSegments; s++)
            {
                var angle = s * MathF.Tau / DomeSegments;
                points[i++] = new Vector3(ring * radius * MathF.Cos(angle), y, ring * radius * MathF.Sin(angle));
            }
        }

        points[i] = new Vector3(0f, height, 0f);
        return points;
    }
}
