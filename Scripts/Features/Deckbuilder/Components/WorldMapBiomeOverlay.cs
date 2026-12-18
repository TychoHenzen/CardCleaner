using System.Collections.Generic;
using CardCleaner.Scripts.Core.Interfaces;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Draws the biome overlay of the world map: one colored sprite on each cell that <see cref="BiomeOverlayPlan"/>
/// tints.
/// </summary>
public class WorldMapBiomeOverlay
{
    private readonly List<Sprite2D> _biomeOverlaySprites = new();
    private readonly Dictionary<string, ImageTexture> _biomeTextures = new();
    private readonly Node _parent;
    private readonly int _tileSize;

    public WorldMapBiomeOverlay(Node parent, int tileSize)
    {
        _parent = parent;
        _tileSize = tileSize;
    }

    /// <summary>
    /// Render biome overlay for the given map data.
    /// </summary>
    public void Render(IGridMap mapData)
    {
        Clear();

        var drawing = BiomeOverlayPlan.Plan(mapData);
        foreach (var (biomeId, color) in BiomeOverlayPlan.Tints)
        {
            if (!_biomeTextures.ContainsKey(biomeId))
                _biomeTextures[biomeId] = CreateColorTexture(color, _tileSize);
        }

        foreach (var (cell, biomeId) in drawing.Cells)
        {
            var sprite = new Sprite2D
            {
                Texture = _biomeTextures[biomeId],
                Position = TileGeometry.CellCenter(cell, _tileSize),
                ZIndex = 10 // Above tiles but below player/enemies
            };

            _parent.AddChild(sprite);
            _biomeOverlaySprites.Add(sprite);
        }

        foreach (var line in drawing.Report)
            ILog.Print(line);
    }

    /// <summary>
    /// Clear all biome overlay sprites.
    /// </summary>
    public void Clear()
    {
        foreach (var sprite in _biomeOverlaySprites)
            sprite.QueueFree();
        _biomeOverlaySprites.Clear();
    }

    private static ImageTexture CreateColorTexture(Color color, int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(color);
        return ImageTexture.CreateFromImage(image);
    }
}
