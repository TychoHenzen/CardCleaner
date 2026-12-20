using System.Collections.Generic;
using System.Linq;
using Godot;

namespace CardCleaner.Scripts.Features.Shop.Building;

/// <summary>
///     Loads one licensed pack mesh at runtime and hides its graybox placeholder.
///     The pack files live in the private Assets submodule (see docs/ASSETS.md), so a missing or
///     unimported file leaves the placeholder visible instead of breaking the scene.
///     The pack FBX files carry no usable texture and are single-sided slabs, so a mesh from a known pack
///     gets that pack's colour atlas on a double-sided material (see <see cref="PackMaterialCatalog" />).
///     The script is a [Tool] so the editor viewport shows the real art instead of the placeholder. The
///     placeholder's Visible flag is an ordinary property that Godot would save into the scene as false, so it is
///     restored around every editor save (the loaded Art child has no owner and is never saved).
/// </summary>
[Tool]
public partial class ShopArtSlot : Node3D
{
    private const float DefaultArtScale = ArtSlotRules.DefaultArtScale;
    private const string ArtNodeName = ArtSlotRules.ArtNodeName;

    // One material per atlas and tint, shared by every slot of that pack with that tint.
    private static readonly Dictionary<(string Atlas, Color Tint), StandardMaterial3D> PackMaterials = [];

    private string _artPath = string.Empty;
    private float _artScale = DefaultArtScale;
    private Vector3 _artOffset = Vector3.Zero;
    private Color _tint = Colors.White;

    /// <summary>Resource path of the imported pack mesh, for example an .fbx under Assets/Synty.</summary>
    [Export(PropertyHint.File, "*.fbx,*.tscn")]
    public string ArtPath
    {
        get => _artPath;
        set
        {
            _artPath = value;
            ReloadInEditor();
        }
    }

    /// <summary>Uniform scale applied to the imported mesh (the pack FBX files import very small).</summary>
    [Export]
    public float ArtScale
    {
        get => _artScale;
        set
        {
            _artScale = value;
            ReloadInEditor();
        }
    }

    /// <summary>
    ///     Where the imported mesh's origin sits in this node's space. Some pack models are authored far from their
    ///     origin; this moves them back onto the slot (it is not multiplied by <see cref="ArtScale" />).
    /// </summary>
    [Export]
    public Vector3 ArtOffset
    {
        get => _artOffset;
        set
        {
            _artOffset = value;
            ReloadInEditor();
        }
    }

    /// <summary>
    ///     Colour multiplied into the pack atlas, so one pack piece can be painted (a warm wall, a wooden floor)
    ///     and still keep the atlas detail. White leaves the atlas as it is.
    /// </summary>
    [Export]
    public Color Tint
    {
        get => _tint;
        set
        {
            _tint = value;
            ReloadInEditor();
        }
    }

    /// <summary>Graybox stand-in that is hidden once the pack mesh is loaded.</summary>
    [Export]
    public Node3D? Placeholder { get; set; }

    /// <summary>True when the pack mesh was found and added under this slot.</summary>
    public bool ArtLoaded { get; private set; }

    /// <summary>True when the mesh also got its pack's colour atlas on a double-sided material.</summary>
    public bool ArtTextured { get; private set; }

    public override void _Ready()
    {
        ShowArt();
    }

    public override void _Notification(int what)
    {
        // Only the editor sends these. Saving with the placeholder hidden would store visible = false in the scene.
        if (ArtSlotRules.PlaceholderOnSave(what == NotificationEditorPreSave, what == NotificationEditorPostSave,
            ArtLoaded)
            is { } shown && Placeholder != null)
            Placeholder.Visible = shown;
    }

    private void ShowArt()
    {
        ArtLoaded = TryLoadArt();
        SyncPlaceholderWithArt();
    }

    // Inspector edits of ArtPath or ArtScale refresh the preview. While a scene loads, Godot sets the exports
    // before the node is in the tree, so nothing reloads then and _Ready does the first load.
    private void ReloadInEditor()
    {
        if (!ArtSlotRules.ReloadsInEditor(Engine.IsEditorHint(), IsInsideTree()))
            return;

        if (GetNodeOrNull(ArtNodeName) is { } old)
        {
            RemoveChild(old);
            old.QueueFree();
        }

        ArtTextured = false;
        ShowArt();
    }

    // The graybox stands in only while no pack mesh is loaded.
    private void SyncPlaceholderWithArt()
    {
        if (Placeholder != null)
            Placeholder.Visible = ArtSlotRules.PlaceholderShown(ArtLoaded);
    }

    private static StandardMaterial3D? PackMaterial(string atlasPath, Color tint)
    {
        if (PackMaterials.TryGetValue((atlasPath, tint), out var cached) && IsInstanceValid(cached))
            return cached;

        if (!ResourceLoader.Exists(atlasPath) || ResourceLoader.Load<Texture2D>(atlasPath) is not { } atlas)
            return null;

        var material = new StandardMaterial3D
        {
            AlbedoTexture = atlas,
            AlbedoColor = tint,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
            Roughness = ArtSlotRules.PackMaterialRoughness
        };
        PackMaterials[(atlasPath, tint)] = material;
        return material;
    }

    private bool ApplyPackMaterial(Node3D art)
    {
        var atlasPath = PackMaterialCatalog.AtlasPathFor(ArtPath);
        if (atlasPath == null || PackMaterial(atlasPath, Tint) is not { } material)
            return false;

        var covered = 0;
        var meshes = art.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>();
        foreach (var mesh in art is MeshInstance3D root ? meshes.Append(root) : meshes)
        {
            mesh.MaterialOverride = material;
            covered++;
        }
        return ArtSlotRules.Textured(covered);
    }

    private bool TryLoadArt()
    {
        if (!ArtSlotRules.CanLoad(ArtPath, path => ResourceLoader.Exists(path)))
            return false;

        var scene = ResourceLoader.Load<PackedScene>(ArtPath);
        if (scene == null)
            return false;

        var art = scene.Instantiate<Node3D>();
        art.Name = ArtNodeName;
        art.Scale = ArtSlotRules.ArtScaleOf(ArtScale);
        art.Position = ArtOffset;
        ArtTextured = ApplyPackMaterial(art);
        AddChild(art);
        return true;
    }
}
