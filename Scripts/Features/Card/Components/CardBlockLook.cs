using Godot;

namespace CardCleaner.Scripts.Features.Card.Components;

/// <summary>
///     The look of cards lying in one neat stack, drawn as a single block instead of one body per card: a cream block
///     as tall as the stack, with a card back on its top face. Nothing in it collides.
/// </summary>
public static class CardBlockLook
{
    /// <summary>The cream of the cards' edges.</summary>
    public static StandardMaterial3D EdgeMaterial() => new() { AlbedoColor = CardBlockPlan.EdgeColor };

    /// <summary>The card back, or a plain blue when the art is not there (a clone without the assets).</summary>
    public static StandardMaterial3D BackMaterial()
    {
        var material = new StandardMaterial3D();
        if (ResourceLoader.Exists(CardBlockPlan.CardBackPath))
            material.AlbedoTexture = ResourceLoader.Load<Texture2D>(CardBlockPlan.CardBackPath);
        else
            material.AlbedoColor = CardBlockPlan.PlainBackColor;
        return material;
    }

    /// <summary>
    ///     Adds a block of <paramref name="size" /> centred at <paramref name="at" /> under <paramref name="parent" />,
    ///     with a card back on its top face.
    /// </summary>
    public static void AddBlock(Node3D parent, Vector3 size, Transform3D at, Material edge, Material back)
    {
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = edge,
            Transform = at,
        });
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = CardBlockPlan.BackSize(size) },
            MaterialOverride = back,
            Transform = CardBlockPlan.BackPose(at, size),
        });
    }
}
