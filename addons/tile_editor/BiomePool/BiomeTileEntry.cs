#if TOOLS
using Godot;

namespace CardCleaner.Addons.TileEditor;

/// <summary>
/// Entry for a tile within a biome pool - includes weight editing.
/// </summary>
[Tool]
public partial class BiomeTileEntry : HBoxContainer
{
    private readonly string? _tileId;
    // Null for a list name that tiles.json defines no tile for. The game's biome lists name the tiles of its own
    // catalog, which the editor does not load, so such a row shows the name alone.
    private readonly EditableTile? _tile;
    private readonly string? _biomeId;
    private readonly TileEditorService? _service;
    private readonly bool _isUniversal;
    private readonly float _weight;
    private readonly bool _isBlocked;

    public BiomeTileEntry() { }

    public BiomeTileEntry(
        EditableTile tile,
        string biomeId,
        TileEditorService service,
        bool isUniversal,
        float weight,
        bool isBlocked)
        : this(tile.Id, tile, biomeId, service, isUniversal, weight, isBlocked)
    {
    }

    /// <summary>
    /// A row for a name on a biome list that tiles.json defines no tile for. It keeps the weight and remove
    /// controls, so the name stays editable and is written back unchanged.
    /// </summary>
    public BiomeTileEntry(
        string tileId,
        string biomeId,
        TileEditorService service,
        float weight,
        bool isBlocked)
        : this(tileId, null, biomeId, service, isUniversal: false, weight, isBlocked)
    {
    }

    private BiomeTileEntry(
        string tileId,
        EditableTile? tile,
        string biomeId,
        TileEditorService service,
        bool isUniversal,
        float weight,
        bool isBlocked)
    {
        _tileId = tileId;
        _tile = tile;
        _biomeId = biomeId;
        _service = service;
        _isUniversal = isUniversal;
        _weight = weight;
        _isBlocked = isBlocked;
    }

    public override void _Ready()
    {
        if (_tileId == null || _service == null || _biomeId == null)
            return;

        CustomMinimumSize = new Vector2(280, 30);
        var indicator = new ColorRect
        {
            CustomMinimumSize = new Vector2(16, 16),
            Color = IndicatorColor()
        };
        AddChild(indicator);

        var nameLabel = new Label
        {
            Text = Shorten(_tile?.Name ?? _tileId),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = _tile == null
                ? $"{_tileId}\nNo tile of this name in tiles.json; the name is kept as written"
                : $"{_tile.Id}\n{_tile.Name}\n({_tile.AtlasX}, {_tile.AtlasY})"
        };
        AddChild(nameLabel);
        AddWeightControl();
        AddRemoveControl();
    }

    private Color IndicatorColor()
    {
        // ASSUMPTION: a name with no tile has no passability to read, so the list it sits on decides the colour.
        var passability = _tile?.Passability ?? (_isBlocked ? "solid" : "passable");
        return passability.ToLowerInvariant() switch
        {
            "solid" => new Color(0.8f, 0.3f, 0.3f),
            "partially_passable" => new Color(0.8f, 0.8f, 0.3f),
            _ => new Color(0.3f, 0.8f, 0.3f)
        };
    }

    private static string Shorten(string text) => text.Length > 12 ? text[..12] + ".." : text;

    private void AddWeightControl()
    {
        if (_isUniversal)
            return;

        var weightSpinBox = new SpinBox
        {
            MinValue = 0.01,
            MaxValue = 1.0,
            Step = 0.01,
            Value = _weight,
            CustomMinimumSize = new Vector2(70, 0),
            TooltipText = "Tile weight (will be normalized on save)"
        };
        weightSpinBox.ValueChanged += OnWeightChanged;
        AddChild(weightSpinBox);
    }

    private void AddRemoveControl()
    {
        if (_isUniversal)
            return;

        var removeButton = new Button
        {
            Text = "X",
            CustomMinimumSize = new Vector2(24, 24),
            TooltipText = "Remove from biome pool"
        };
        removeButton.Pressed += RemoveFromBiome;
        AddChild(removeButton);
    }

    private void OnWeightChanged(double newValue)
    {
        var biome = _service!.GetBiome(_biomeId!);
        if (biome == null)
            return;

        var pool = _isBlocked ? biome.BlockedTiles : biome.PassableTiles;
        if (!pool.ContainsKey(_tileId!))
            return;

        pool[_tileId!] = (float)newValue;
        _service.UpdateBiome(biome);
    }

    private void RemoveFromBiome()
    {
        var biome = _service!.GetBiome(_biomeId!);
        if (biome == null)
            return;

        var pool = _isBlocked ? biome.BlockedTiles : biome.PassableTiles;
        if (pool.Remove(_tileId!))
            _service.UpdateBiome(biome);
    }
}
#endif
