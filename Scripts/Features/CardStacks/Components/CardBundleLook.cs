using CardCleaner.Scripts.Features.Card.Components;
using CardCleaner.Scripts.Features.CardStacks.Models;
using Godot;

namespace CardCleaner.Scripts.Features.CardStacks.Components;

/// <summary>
///     The look of a deck (a block of cards with a strap crossed round it, its shapes from
///     <see cref="BundleShapes" />). A pile's own look is <see cref="PileLook" />. Every part is built under the
///     bundle's look node and collides with nothing.
/// </summary>
internal static class CardBundleLook
{
    private static readonly Color StrapColor = new(0.35f, 0.12f, 0.1f);

    /// <summary>A block of <paramref name="size" /> standing on the origin, with a strap crossed round it.</summary>
    public static void AddDeck(Node3D parent, Vector3 size)
    {
        var centre = new Transform3D(Basis.Identity, new Vector3(0f, size.Y / 2f, 0f));
        CardBlockLook.AddBlock(parent, size, centre, CardBlockLook.EdgeMaterial(), CardBlockLook.BackMaterial());

        var strap = new StandardMaterial3D { AlbedoColor = StrapColor };
        var straps = BundleShapes.Straps(size);
        AddStrap(parent, straps.Across, centre, strap);
        AddStrap(parent, straps.Along, centre, strap);
    }

    private static void AddStrap(Node3D parent, Vector3 size, Transform3D at, Material material) =>
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = material,
            Transform = at,
        });
}
