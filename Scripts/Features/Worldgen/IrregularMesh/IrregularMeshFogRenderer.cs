using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Rendering;
using Godot;

namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh;

/// <summary>
/// Renders fog of war overlay for irregular mesh terrain.
/// Uses an ArrayMesh to draw semi-transparent quads over hidden/revealed cells.
/// </summary>
public partial class IrregularMeshFogRenderer : Node2D
{
    private IIrregularMesh? _mesh;
    private IrregularMeshFogOfWar? _fogOfWar;
    private MeshInstance2D? _fogMeshInstance;
    private bool _needsRebuild = true;

    /// <summary>
    /// Color for completely hidden cells (90% opacity to preview map).
    /// </summary>
    [Export]
    public Color HiddenColor { get; set; } = new Color(0, 0, 0, 0.9f);

    /// <summary>
    /// Color for revealed but not currently visible cells.
    /// </summary>
    [Export]
    public Color RevealedColor { get; set; } = new Color(0, 0, 0, 0.5f);

    /// <summary>
    /// Color for currently visible cells (usually transparent).
    /// </summary>
    [Export]
    public Color VisibleColor { get; set; } = new Color(0, 0, 0, 0.0f);

    /// <summary>
    /// Z-index for the fog overlay (should be above terrain and decorations).
    /// </summary>
    [Export]
    public int FogZIndex { get; set; } = 50;

    /// <summary>
    /// Whether to use smooth transitions at fog edges.
    /// </summary>
    [Export]
    public bool SmoothEdges { get; set; } = true;

    /// <summary>
    /// World scale for the mesh.
    /// </summary>
    public float WorldScale { get; set; } = 1f;

    /// <summary>
    /// World offset for the mesh.
    /// </summary>
    public Vector2 WorldOffset { get; set; } = Vector2.Zero;

    public override void _Ready()
    {
        _fogMeshInstance = new MeshInstance2D
        {
            Name = "FogMesh",
            ZIndex = FogZIndex
        };
        AddChild(_fogMeshInstance);
    }

    /// <summary>
    /// Initialize the fog renderer.
    /// </summary>
    /// <param name="mesh">The irregular mesh.</param>
    /// <param name="fogOfWar">The fog of war state tracker.</param>
    public void Initialize(IIrregularMesh mesh,IrregularMeshFogOfWar fogOfWar)
    {
        _mesh = mesh;
        _fogOfWar = fogOfWar;

        // Subscribe to fog changes
        _fogOfWar.VisibilityChanged += OnVisibilityChanged;

        _needsRebuild = true;
    }

    /// <summary>
    /// Set world transform for the fog mesh.
    /// </summary>
    public void SetWorldTransform(float scale, Vector2 offset)
    {
        WorldScale = scale;
        WorldOffset = offset;
        _needsRebuild = true;
    }

    /// <summary>
    /// Force a rebuild of the fog mesh.
    /// </summary>
    public void Rebuild()
    {
        _needsRebuild = true;
    }

    public override void _Process(double delta)
    {
        if (_needsRebuild && _mesh != null && _fogOfWar != null)
        {
            RebuildFogMesh();
            _needsRebuild = false;
        }
    }

    private void OnVisibilityChanged(IReadOnlySet<int> changedCells)
    {
        _needsRebuild = true;
    }

    private void RebuildFogMesh()
    {
        if (_mesh == null || _fogOfWar == null || _fogMeshInstance == null)
            return;

        var vertices = FogMeshPlan.Build(_mesh, _fogOfWar, Palette, WorldScale, WorldOffset, SmoothEdges);
        _fogMeshInstance.Mesh = VertexMeshBuilder.Build(vertices, false, true, false);
    }

    private FogPalette Palette => new(HiddenColor, RevealedColor, VisibleColor);

    /// <summary>
    /// Get the alpha value for a fog state.
    /// </summary>
    public float GetFogAlpha(FogState state)
    {
        return Palette.AlphaOf(state);
    }

    /// <summary>
    /// Set custom fog colors.
    /// </summary>
    public void SetFogColors(Color hidden, Color revealed, Color visible)
    {
        HiddenColor = hidden;
        RevealedColor = revealed;
        VisibleColor = visible;
        _needsRebuild = true;
    }

    /// <summary>
    /// Enable or disable smooth edge transitions.
    /// </summary>
    public void SetSmoothEdges(bool enabled)
    {
        if (SmoothEdges != enabled)
        {
            SmoothEdges = enabled;
            _needsRebuild = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _fogOfWar != null)
        {
            _fogOfWar.VisibilityChanged -= OnVisibilityChanged;
        }
        base.Dispose(disposing);
    }
}
