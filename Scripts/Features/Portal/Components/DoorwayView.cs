using System.Linq;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Components;

/// <summary>
///     The live picture in an open doorway. Its camera stands where the viewer's camera will stand after crossing and
///     renders the world at the screen's size; <see cref="Surface" /> shows it at each pixel's own screen position, so
///     the opening looks like a hole into the far side from any angle and does not jump when the viewer crosses.
/// </summary>
public partial class DoorwayView : Node
{
    /// <summary>Visual layer 20, which holds the doorway surfaces and which no doorway camera renders.</summary>
    public const uint SurfaceLayer = 1u << 19;

    /// <summary>The surface shader's parameter that takes the rendered picture.</summary>
    public const string TextureParameter = "view_texture";

    private SubViewport? _viewport;
    private Camera3D? _camera;
    private SpotLight3D? _light;
    private Environment? _source;

    /// <summary>The mesh that fills the opening. Its material is the doorway surface shader.</summary>
    [Export]
    public MeshInstance3D? Surface { get; set; }

    /// <summary>
    ///     A shallow box just inside the opening, with its faces turned inwards, that shows the same picture. Where
    ///     the viewer's near plane has passed through <see cref="Surface" />, it is what still fills the opening, so
    ///     the picture never flickers to the wall behind the surface as the viewer reaches the doorway's plane.
    /// </summary>
    [Export]
    public MeshInstance3D? Recess { get; set; }

    /// <summary>True while the camera renders, which is only while the viewer can see the opening.</summary>
    public bool Rendering => _viewport?.RenderTargetUpdateMode == SubViewport.UpdateMode.Always;

    /// <summary>The camera that renders the picture, or null before the node is ready.</summary>
    public Camera3D? Camera => _camera;

    /// <summary>The viewport the picture is rendered into, or null before the node is ready.</summary>
    public SubViewport? Picture => _viewport;

    public override void _Ready()
    {
        _camera = new Camera3D { Name = "Camera", PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        _light = new SpotLight3D { Name = "EyeLight", Visible = false };
        _camera.AddChild(_light);
        // HDR keeps the picture linear and unclamped, so the screen's own tonemapper applies to it once.
        _viewport = new SubViewport
        {
            Name = "Picture",
            UseHdr2D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            AudioListenerEnable3D = false,
            GuiDisableInput = true
        };
        _viewport.AddChild(_camera);
        AddChild(_viewport);
        _camera.Current = true;

        // Each doorway shows its own picture, so it takes its own copy of the material the doorway scene shares.
        if (Surface?.MaterialOverride is not ShaderMaterial shared)
            return;
        var material = (ShaderMaterial)shared.Duplicate();
        material.SetShaderParameter(TextureParameter, _viewport.GetTexture());
        Surface.MaterialOverride = material;
        if (Recess != null)
            Recess.MaterialOverride = material;
    }

    /// <summary>
    ///     Renders this frame's picture of <paramref name="passage" />'s far side for <paramref name="viewer" />, or
    ///     nothing while either is missing (a shut door) or the viewer stands behind the doorway or looks away.
    /// </summary>
    public void Follow(DoorwayPassage? passage, Camera3D? viewer)
    {
        if (passage is not { } doorway || viewer == null || !CanSee(doorway, viewer))
        {
            Stop();
            return;
        }

        Show(doorway, viewer);
    }

    private static bool CanSee(DoorwayPassage passage, Camera3D viewer)
    {
        var eye = viewer.GetGlobalTransformInterpolated().Origin;
        return PortalView.CanSee(passage, eye, viewer.GetFrustum());
    }

    private void Show(DoorwayPassage passage, Camera3D viewer)
    {
        if (_viewport == null || _camera == null)
            return;

        var placed = passage.Carry(viewer.GetGlobalTransformInterpolated());
        _camera.GlobalTransform = placed;
        _camera.Fov = viewer.Fov;
        _camera.KeepAspect = viewer.KeepAspect;
        _camera.HOffset = viewer.HOffset;
        _camera.VOffset = viewer.VOffset;
        _camera.Far = viewer.Far;
        _camera.CullMask = viewer.CullMask & ~SurfaceLayer;
        _camera.Near = PortalView.NearPlane(placed, passage.ExitCorners(), viewer.Near);
        _camera.Environment = PictureEnvironment(viewer);
        var screen = (Vector2I)viewer.GetViewport().GetVisibleRect().Size;
        if (_viewport.Size != screen)
            _viewport.Size = screen;
        CopyEyeLight(viewer);
        Render(SubViewport.UpdateMode.Always);
    }

    private void Stop()
    {
        if (_light != null)
            _light.Visible = false;
        Render(SubViewport.UpdateMode.Disabled);
    }

    private void Render(SubViewport.UpdateMode mode)
    {
        if (_viewport != null && _viewport.RenderTargetUpdateMode != mode)
            _viewport.RenderTargetUpdateMode = mode;
    }

    // The viewer's environment without the steps the screen applies again to the surface: a linear tonemapper at
    // exposure 1, no glow and no colour adjustment. Built once per source environment.
    private Environment? PictureEnvironment(Camera3D viewer)
    {
        var source = viewer.Environment ?? viewer.GetWorld3D()?.Environment;
        if (source == null || source == _source)
            return _camera?.Environment;

        _source = source;
        var picture = (Environment)source.Duplicate();
        picture.TonemapMode = Environment.ToneMapper.Linear;
        picture.TonemapExposure = 1f;
        picture.GlowEnabled = false;
        picture.AdjustmentEnabled = false;
        return picture;
    }

    // ASSUMPTION: the only light that moves with a view is a spotlight directly under its camera, as the player's
    // flashlight is; without the copy the far side would light up at the moment of crossing.
    private void CopyEyeLight(Camera3D viewer)
    {
        var carried = viewer.GetChildren().OfType<SpotLight3D>().FirstOrDefault();
        if (_light == null || carried is not { Visible: true })
        {
            if (_light != null)
                _light.Visible = false;
            return;
        }

        _light.Visible = true;
        _light.Transform = carried.Transform;
        _light.LightColor = carried.LightColor;
        _light.LightEnergy = carried.LightEnergy;
        _light.SpotRange = carried.SpotRange;
        _light.SpotAngle = carried.SpotAngle;
        _light.SpotAttenuation = carried.SpotAttenuation;
    }
}
