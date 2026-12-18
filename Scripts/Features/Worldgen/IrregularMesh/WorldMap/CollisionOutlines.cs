using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.WorldMap;

/// <summary>
/// The outlines of the quads that block line of sight, in world space, which become collision shapes for
/// <see cref="CardCleaner.Scripts.Core.Services.RaycastVisibilityChecker"/>.
/// </summary>
internal static class CollisionOutlines
{
    /// <summary>
    /// One polygon per opaque quad: its corners times <paramref name="worldScale"/> plus
    /// <paramref name="worldOffset"/>. A transparent cell has none.
    /// </summary>
    internal static List<Vector2[]> OpaquePolygons(
        IIrregularMesh mesh, IMapData mapData, float worldScale, Vector2 worldOffset)
    {
        var polygons = new List<Vector2[]>();
        foreach (var quad in mesh.Quads)
        {
            if (mapData.IsTransparent(quad.Id))
                continue;

            var corners = quad.GetCornerPositions();
            var worldCorners = new Vector2[corners.Length];
            for (var i = 0; i < corners.Length; i++)
                worldCorners[i] = corners[i] * worldScale + worldOffset;

            polygons.Add(worldCorners);
        }

        return polygons;
    }
}
