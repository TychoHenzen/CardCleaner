using System;
using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Draws the fog of war sprites of the world map. The state of each cell lives in the plain <see cref="IFogGrid"/>;
/// this class makes a sprite for each cell and sets its opacity to match.
/// Implements IPassiveFogOfWar for receiving pre-computed visibility from game session.
/// </summary>
public class WorldMapFogManager : IPassiveFogOfWar
{
    private readonly IFogGrid _grid = FogGrids.Create();
    private readonly List<Sprite2D> _fogSprites = new();

    private ImageTexture? _fogTexture;
    private readonly int _tileSize;
    private readonly Node _parent;

    public event Action<IReadOnlySet<int>>? VisibilityChanged;

    public IReadOnlySet<int> CurrentlyVisibleCells => _grid.CurrentlyVisibleCells;
    public IReadOnlySet<int> SeenCells => _grid.SeenCells;

    public WorldMapFogManager(Node parent, int tileSize)
    {
        _parent = parent;
        _tileSize = tileSize;
    }

    /// <summary>
    /// Initialize fog of war for a map of the given size.
    /// </summary>
    public void Initialize(Vector2I mapSize)
    {
        Clear();
        _grid.Cover(mapSize.X, mapSize.Y);
        _fogTexture ??= CreateColorTexture(new Color(0, 0, 0, 1), _tileSize);

        for (var cellId = 0; cellId < _grid.CellCount; cellId++)
        {
            var sprite = new Sprite2D
            {
                Texture = _fogTexture,
                Position = TileGeometry.CellCenter(new Vector2I(cellId % mapSize.X, cellId / mapSize.X), _tileSize),
                ZIndex = 50,
                Modulate = Opacity(FogGrids.HiddenOpacity)
            };

            _parent.AddChild(sprite);
            _fogSprites.Add(sprite);
        }
    }

    #region IFogOfWar Implementation

    public FogState GetFogState(int cellId) => _grid.GetState(cellId);

    public bool IsVisible(int cellId) => GetFogState(cellId) == FogState.Visible;

    public bool HasBeenSeen(int cellId) => GetFogState(cellId) != FogState.Hidden;

    public void RevealAll()
    {
        var changed = _grid.RevealAll();
        foreach (var sprite in _fogSprites)
            sprite.Modulate = Opacity(FogGrids.VisibleOpacity);

        Announce(changed);
    }

    public void Reset()
    {
        var changed = _grid.HideAll();
        foreach (var sprite in _fogSprites)
            sprite.Modulate = Opacity(FogGrids.HiddenOpacity);

        Announce(changed);
    }

    #endregion

    #region IPassiveFogOfWar Implementation

    /// <summary>
    /// Update visibility based on externally computed seen and visible cell ID sets.
    /// </summary>
    public void UpdateVisibility(IReadOnlySet<int> seenCellIds, IReadOnlySet<int> visibleCellIds)
    {
        var changed = _grid.Apply(seenCellIds, visibleCellIds);
        for (var cellId = 0; cellId < _fogSprites.Count; cellId++)
        {
            if (FogGrids.OpacityAfterUpdate(_grid.GetState(cellId)) is { } opacity)
                _fogSprites[cellId].Modulate = Opacity(opacity);
        }

        Announce(changed);
    }

    #endregion

    /// <summary>
    /// Clear all fog sprites and state.
    /// </summary>
    public void Clear()
    {
        foreach (var sprite in _fogSprites)
            sprite.QueueFree();
        _fogSprites.Clear();
        _grid.Clear();
    }

    /// <summary>
    /// Number of fog sprites currently managed.
    /// </summary>
    public int SpriteCount => _fogSprites.Count;

    private void Announce(IReadOnlyCollection<int> changedCells)
    {
        if (changedCells.Count > 0)
            VisibilityChanged?.Invoke(new HashSet<int>(changedCells));
    }

    private static Color Opacity(float alpha) => new(1, 1, 1, alpha);

    private static ImageTexture CreateColorTexture(Color color, int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(color);
        return ImageTexture.CreateFromImage(image);
    }
}
