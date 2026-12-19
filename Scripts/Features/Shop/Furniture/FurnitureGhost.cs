using Godot;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>
///     The translucent box that previews a furniture placement. It is green where the piece may go and red where it
///     may not. It has no collision and joins no group, so it never blocks or is blocked.
/// </summary>
public partial class FurnitureGhost : Node3D
{
    private MeshInstance3D? _body;
    private StandardMaterial3D? _material;

    /// <summary>Sizes the box to the footprint and height; calling it again resizes the same box.</summary>
    public void Configure(FurnitureFootprint footprint, float height)
    {
        if (_body == null)
        {
            _material = new StandardMaterial3D
            {
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            };
            _body = new MeshInstance3D { MaterialOverride = _material };
            AddChild(_body);
        }

        var volume = FurnitureVolume.Standing(footprint.Width, height, footprint.Depth);
        _body!.Mesh = new BoxMesh { Size = new Vector3(volume.Width, volume.Height, volume.Depth) };
        _body.Position = new Vector3(volume.CentreX, volume.CentreY, volume.CentreZ);
    }

    /// <summary>Moves the ghost to the pose and tints it by validity.</summary>
    public void Show(FurniturePose pose, bool valid)
    {
        Position = new Vector3(pose.X, 0f, pose.Z);
        Rotation = new Vector3(0f, FurniturePlacementModel.Yaw(pose.QuarterTurns), 0f);
        Visible = true;
        if (_material != null)
        {
            var tint = PlacementRules.GhostTintOf(valid);
            _material.AlbedoColor = new Color(tint.R, tint.G, tint.B, tint.A);
        }
    }

    /// <summary>The albedo colour the ghost is showing.</summary>
    public Color Tint => _material?.AlbedoColor ?? default;
}
