namespace CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug;

using Godot;
using System;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.IrregularMesh.Debug.Painting;

/// <summary>
/// Editor preview node for visualizing irregular mesh generation and rendering.
/// Add this to a scene to visualize the mesh generation pipeline in the Godot editor.
/// </summary>
[Tool]
public partial class IrregularMeshPreview : Node2D
{
    private IIrregularMesh? _mesh;
    private IrregularTerrainRenderer? _renderer;
    private bool _needsRebuild = true;

    /// <summary>
    /// Number of hexagonal rings (determines mesh size).
    /// </summary>
    [Export(PropertyHint.Range, "1,20")]
    public int Rings
    {
        get => _rings;
        set { _rings = value; _needsRebuild = true; }
    }
    private int _rings = IrregularMeshPreviewDefaults.Rings;

    /// <summary>
    /// Radius of each hexagon in world units.
    /// </summary>
    [Export(PropertyHint.Range, "0.5,5.0")]
    public float HexRadius
    {
        get => _hexRadius;
        set { _hexRadius = value; _needsRebuild = true; }
    }
    private float _hexRadius = IrregularMeshPreviewDefaults.HexRadius;

    /// <summary>
    /// Probability of merging triangles into quads.
    /// </summary>
    [Export(PropertyHint.Range, "0.0,1.0")]
    public float MergeProbability
    {
        get => _mergeProbability;
        set { _mergeProbability = value; _needsRebuild = true; }
    }
    private float _mergeProbability = IrregularMeshPreviewDefaults.MergeProbability;

    /// <summary>
    /// Number of Lloyd relaxation iterations.
    /// </summary>
    [Export(PropertyHint.Range, "0,30")]
    public int RelaxationIterations
    {
        get => _relaxationIterations;
        set { _relaxationIterations = value; _needsRebuild = true; }
    }
    private int _relaxationIterations = IrregularMeshPreviewDefaults.RelaxationIterations;

    /// <summary>
    /// Random seed for reproducible generation.
    /// </summary>
    [Export]
    public int Seed
    {
        get => _seed;
        set { _seed = value; _needsRebuild = true; }
    }
    private int _seed = IrregularMeshPreviewDefaults.Seed;

    /// <summary>
    /// Transition key for atlas lookup (e.g., "grass3|base_grass1").
    /// </summary>
    [Export]
    public string TransitionKey { get; set; } = "mound1|base_sand2";

    /// <summary>
    /// Use solid colors instead of atlas textures (for testing).
    /// </summary>
    [Export]
    public bool UseSolidColors { get; set; }

    /// <summary>
    /// Number of terrain islands to generate.
    /// </summary>
    [Export(PropertyHint.Range, "1,20")]
    public int NumIslands
    {
        get => _numIslands;
        set { _numIslands = value; _needsRebuild = true; }
    }
    private int _numIslands = IrregularMeshPreviewDefaults.NumIslands;

    /// <summary>
    /// Show wireframe overlay.
    /// </summary>
    [Export]
    public bool ShowWireframe
    {
        get => _showWireframe;
        set
        {
            _showWireframe = value;
            QueueRedraw();
        }
    }
    private bool _showWireframe = true;

    /// <summary>
    /// Show vertex markers.
    /// </summary>
    [Export]
    public bool ShowVertices
    {
        get => _showVertices;
        set
        {
            _showVertices = value;
            QueueRedraw();
        }
    }
    private bool _showVertices;

    /// <summary>
    /// Scale for visualization (pixels per world unit).
    /// </summary>
    [Export(PropertyHint.Range, "10,200")]
    public float VisualScale
    {
        get => _visualScale;
        set
        {
            _visualScale = value;
            UpdateTransform();
        }
    }
    private float _visualScale = IrregularMeshPreviewDefaults.VisualScale;

    /// <summary>
    /// Button to regenerate mesh.
    /// </summary>
    [Export]
    public bool Regenerate
    {
        get => false;
        set { if (value) GenerateMesh(); }
    }

    public override void _Ready()
    {
        _renderer = new IrregularTerrainRenderer();
        AddChild(_renderer);

        // The preview runs outside the game's services, so it builds its own resolver for the renderer.
        try
        {
            _renderer.SetTransitionResolver(TransitionResolvers.Create(new GodotAssetPaths()));
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[IrregularMeshPreview] Failed to load the transition map: {ex.Message}");
        }

        UpdateTransform();

        if (!Engine.IsEditorHint())
        {
            GenerateMesh();
        }
    }

    public override void _Process(double delta)
    {
        if (_needsRebuild && !Engine.IsEditorHint())
        {
            GenerateMesh();
        }
    }

    private void UpdateTransform()
    {
        if (_renderer != null)
        {
            _renderer.Scale = PreviewOverlay.ScreenScale(_visualScale);
        }
    }

    private void GenerateMesh()
    {
        _needsRebuild = false;

        var preview = IrregularMeshPreviewGeneration.Generate(
            _rings, _hexRadius, _mergeProbability, _relaxationIterations, _seed, _numIslands);
        GD.Print($"[IrregularMeshPreview] {preview.GenerationText}");
        _mesh = preview.Mesh;
        GD.Print($"[IrregularMeshPreview] {preview.TerrainText}");

        RenderMesh();

        QueueRedraw();
    }

    private void RenderMesh()
    {
        if (_mesh == null || _renderer == null) return;

        _renderer.VariantSeed = _seed;

        if (UseSolidColors)
        {
            _renderer.RenderTerrainSolid(_mesh);
        }
        else
        {
            // Use RenderTerrain with transition key override if specified
            _renderer.RenderTerrain(_mesh);
        }
    }

    public override void _Draw()
    {
        if (_mesh == null) return;

        MeshDebugPainter.Paint(this, PreviewOverlay.Build(_mesh, _visualScale, _showWireframe, _showVertices));
    }

    /// <summary>
    /// Default values for property revert (inspector reset button).
    /// </summary>
    public override bool _PropertyCanRevert(StringName property)
    {
        return FindDefault(property.ToString()).HasValue || base._PropertyCanRevert(property);
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        return FindDefault(property.ToString()) ?? base._PropertyGetRevert(property);
    }

    // The default of the named property, or null when the property has no revert default.
    private static Variant? FindDefault(string property)
    {
        if (IrregularMeshPreviewDefaults.IntFor(property) is { } whole)
            return whole;
        if (IrregularMeshPreviewDefaults.FloatFor(property) is { } decimalValue)
            return decimalValue;
        return null;
    }
}
