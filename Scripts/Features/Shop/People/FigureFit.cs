using Godot;

namespace CardCleaner.Scripts.Features.Shop.People;

/// <summary>
///     Measures the model a <see cref="HumanFigure" /> wears, and has <see cref="FigureStance" /> say where it stands.
/// </summary>
internal static class FigureFit
{
    /// <summary>The transform that stands <paramref name="model" /> <paramref name="height" /> metres tall.</summary>
    public static Transform3D Standing(Node3D model, float height, float yawDegrees) =>
        FigureStance.Standing(MeshBounds(model, Transform3D.Identity, null), height, yawDegrees);

    // The box around every mesh under node, in the frame toModel maps node into. The model's own transform is left
    // out: the bounds are measured as if the model stood untransformed on the figure.
    private static Aabb? MeshBounds(Node node, Transform3D toModel, Aabb? bounds)
    {
        if (node is MeshInstance3D { Mesh: not null } mesh)
        {
            var box = toModel * mesh.GetAabb();
            bounds = bounds is { } sofar ? sofar.Merge(box) : box;
        }

        foreach (var child in node.GetChildren())
        {
            var childToModel = child is Node3D spatial ? toModel * spatial.Transform : toModel;
            bounds = MeshBounds(child, childToModel, bounds);
        }

        return bounds;
    }
}
