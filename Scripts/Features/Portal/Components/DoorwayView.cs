using System.Linq;
using CardCleaner.Scripts.Features.Portal.Models;
using Godot;

namespace CardCleaner.Scripts.Features.Portal.Components;

/// <summary>
///     The live picture inside an open doorway. A camera of its own stands where the viewer's camera will stand once
///     it has stepped through (<see cref="PortalView" />), renders the world at the screen's size into a viewport,
///     and <see cref="Surface" /> shows that picture at each pixel's own screen position, so the opening looks like a
///     hole into the other area from any angle and the picture does not jump when the viewer crosses.
///     The picture is rendered with a linear tonemapper and no glow into an HDR viewport, so the screen's own
///     tonemapper, glow and exposure apply to it once, exactly as to the room the viewer will stand in. The doorway
///     cameras leave out <see cref="SurfaceLayer" />, so no doorway shows a doorway's picture. A spotlight carried
///     by the viewer's camera (the player's flashlight) is copied onto this camera while it renders.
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

    /// <summary>True while the camera renders the picture, which is only while the viewer can see the opening.</summary>
    public bool Rendering { get; private set; }

    /// <summary>The camera that renders the picture, or null before the node is ready.</summary>
    public Camera3D? Camera => _camera;

    /// <summary>The viewport the picture is rendered into, or null before the node is ready.</summary>
    public SubViewport? Picture => _viewport;

    public override void _Ready()
    {
        _camera = new Camera3D { Name = "Camera", PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        _light = new SpotLight3D { Name = "EyeLight", Visible = false };
        _camera.AddChild(_light);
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
    }

    /// <summary>
    ///     Renders this frame's picture for <paramref name="viewer" /> looking into the doorway at
    ///     <paramref name="entry" />, whose far side is <paramref name="exit" />. Renders nothing while the viewer
    ///     stands behind the doorway or looks away from it.
    /// </summary>
    public void Show(Transform3D entry, Transform3D exit, Camera3D viewer, DoorwayOpening opening)
    {
        if (_viewport == null || _camera == null)
            return;

        var view = viewer.GetGlobalTransformInterpolated();
        var corners = opening.Corners().Select(corner => entry * corner).ToArray();
        if (!PortalView.CanSee(entry, view.Origin, viewer.GetFrustum(), corners))
        {
            Hide();
            return;
        }

        var placed = PortalTransform.Map(view, entry, exit);
        _camera.GlobalTransform = placed;
        _camera.Fov = viewer.Fov;
        _camera.KeepAspect = viewer.KeepAspect;
        _camera.HOffset = viewer.HOffset;
        _camera.VOffset = viewer.VOffset;
        _camera.Far = viewer.Far;
        _camera.CullMask = viewer.CullMask & ~SurfaceLayer;
        _camera.Near = PortalView.NearPlane(placed, PortalView.ExitCorners(opening, entry, exit), viewer.Near);
        _camera.Environment = PictureEnvironment(viewer);
        var screen = (Vector2I)viewer.GetViewport().GetVisibleRect().Size;
        if (_viewport.Size != screen)
            _viewport.Size = screen;
        CopyEyeLight(viewer);
        SetRendering(true);
    }

    /// <summary>Stops rendering the picture.</summary>
    public void Hide()
    {
        if (_light != null)
            _light.Visible = false;
        SetRendering(false);
    }

    private void SetRendering(bool rendering)
    {
        Rendering = rendering;
        var mode = rendering ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (_viewport != null && _viewport.RenderTargetUpdateMode != mode)
            _viewport.RenderTargetUpdateMode = mode;
    }

    // The viewer's environment with the steps that the screen applies again to the surface turned off: a linear
    // tonemapper at exposure 1, no glow and no colour adjustment. Built once per source environment.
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
        if (_light == null)
            return;

        var carried = viewer.GetChildren().OfType<SpotLight3D>().FirstOrDefault();
        _light.Visible = carried?.Visible == true;
        if (carried == null)
            return;

        _light.Transform = carried.Transform;
        _light.LightColor = carried.LightColor;
        _light.LightEnergy = carried.LightEnergy;
        _light.SpotRange = carried.SpotRange;
        _light.SpotAngle = carried.SpotAngle;
        _light.SpotAttenuation = carried.SpotAttenuation;
        _light.ShadowEnabled = carried.ShadowEnabled;
    }
}
