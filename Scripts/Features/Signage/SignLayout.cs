using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Signage;

/// <summary>
///     How a sign board is put together: the colour of its board, the faces that print its text, the rods or the post
///     that hold it and whether a text fits on it.
/// </summary>
public static class SignLayout
{
    private const float TextLift = 0.002f;
    private const float TextFill = 0.92f;
    private const float RodRadius = 0.008f;
    private const float PostRadius = 0.02f;
    private const float RodInset = 0.15f;
    private static readonly Color ScreenColor = new(0.02f, 0.03f, 0.03f);

    /// <summary>A screen is a dark panel, any other sign is painted.</summary>
    public static Color BoardColor(bool screen, Color painted) => screen ? ScreenColor : painted;

    /// <summary>The front face, then the back one for a two-sided board, turned the other way.</summary>
    public static IReadOnlyList<SignFace> Faces(Vector2 size, float thickness, float pixelSize, bool twoSided,
        bool screen)
    {
        var width = size.X * TextFill / pixelSize;
        var depth = thickness / 2f + TextLift;
        var front = new SignFace("Front", new Vector3(0f, 0f, depth), 0f, width, !screen);
        return twoSided
            ? [front, new SignFace("Back", new Vector3(0f, 0f, -depth), MathF.PI, width, !screen)]
            : [front];
    }

    /// <summary>
    ///     A post drops from the bottom edge, two hanging rods rise from the top edge inside its ends, and a wall sign
    ///     or a mount of no length has neither.
    /// </summary>
    public static IReadOnlyList<SignRod> Rods(SignMount mount, float mountLength, Vector2 size)
    {
        if (mount == SignMount.Wall || mountLength <= 0f)
            return [];

        var height = (size.Y + mountLength) / 2f;
        if (mount == SignMount.Post)
            return [new SignRod("Post", PostRadius, new Vector3(0f, -height, 0f))];

        var reach = size.X / 2f - CoreMath.Min(RodInset, size.X / 4f);
        return
        [
            new SignRod("RodLeft", RodRadius, new Vector3(-reach, height, 0f)),
            new SignRod("RodRight", RodRadius, new Vector3(reach, height, 0f))
        ];
    }

    /// <summary>
    ///     True when a text of <paramref name="printed" /> font pixels, set unwrapped, stays inside the printable part
    ///     of the board: every line within the margins and all lines within its height.
    /// </summary>
    public static bool Fits(Vector2 printed, float pixelSize, Vector2 size) =>
        printed.X * pixelSize <= size.X * TextFill && printed.Y * pixelSize <= size.Y;
}
