using CardCleaner.Scripts.Core.Numerics;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>
///     Where a person's model stands: scaled so its meshes stand a given height with their lowest point on the
///     figure's origin, and turned so its face looks down -Z. It takes the box around the meshes as a value.
/// </summary>
internal static class FigureStance
{
    /// <summary>
    ///     The transform that stands a model whose meshes fill <paramref name="bounds" /> <paramref name="height" />
    ///     metres tall, turned by <paramref name="yawDegrees" />. A model with no mesh height is only turned.
    ///     ASSUMPTION (Low): a model stands centred over its own origin, so only its height and floor are corrected.
    /// </summary>
    public static Transform3D Standing(Aabb? bounds, float height, float yawDegrees)
    {
        var turn = new Basis(Vector3.Up, CoreMath.DegToRad(yawDegrees));
        if (bounds is not { } box || box.Size.Y <= 0f)
            return new Transform3D(turn, Vector3.Zero);

        var scale = height / box.Size.Y;
        return new Transform3D(turn.Scaled(Vector3.One * scale), new Vector3(0f, -box.Position.Y * scale, 0f));
    }
}
