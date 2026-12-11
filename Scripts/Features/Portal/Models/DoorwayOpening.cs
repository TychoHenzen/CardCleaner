using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     The see-through opening of a doorway in its node's local frame: a rectangle in the local XY plane (z = 0),
///     centred on local X and running from <see cref="Bottom" /> to <see cref="Top" />. The doorway faces its local +Z.
/// </summary>
public readonly record struct DoorwayOpening(float HalfWidth, float Bottom, float Top)
{
    /// <summary>The opening's four corners, local to the doorway: bottom left, bottom right, top right, top left.</summary>
    public Vector3[] Corners()
    {
        return
        [
            new Vector3(-HalfWidth, Bottom, 0f), new Vector3(HalfWidth, Bottom, 0f),
            new Vector3(HalfWidth, Top, 0f), new Vector3(-HalfWidth, Top, 0f)
        ];
    }
}
