using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Models;

/// <summary>
///     A doorway as seen from its near side: where it stands (<see cref="Entry" />, facing its local +Z), where it
///     leads (<see cref="Exit" />) and its <see cref="Opening" />. Everything is carried across as the player is.
/// </summary>
public readonly record struct DoorwayPassage(Transform3D Entry, Transform3D Exit, DoorwayOpening Opening)
{
    /// <summary>The opening's corners in world space on the near side.</summary>
    public Vector3[] EntryCorners()
    {
        var entry = Entry;
        return Opening.Corners().Select(corner => entry * corner).ToArray();
    }

    /// <summary>The opening's corners in world space on the far side, where a carried view looks through.</summary>
    public Vector3[] ExitCorners()
    {
        var passage = this;
        return EntryCorners().Select(corner => PortalTransform.MapPoint(corner, passage.Entry, passage.Exit))
            .ToArray();
    }

    /// <summary>A view on the near side, carried to where it will be once it has stepped through.</summary>
    public Transform3D Carry(Transform3D view)
    {
        return PortalTransform.Map(view, Entry, Exit);
    }

    /// <summary>True when <paramref name="point" /> is on the room side of the doorway.</summary>
    public bool IsInFront(Vector3 point)
    {
        return (Entry.AffineInverse() * point).Z > 0f;
    }
}
