using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Models;

/// <summary>
/// Owns the red enemy marker sprites drawn into the world map viewport.
/// </summary>
internal sealed class EnemySpriteLayer
{
    private readonly SubViewport? _viewport;
    private readonly List<Sprite2D> _sprites = new();

    internal EnemySpriteLayer(SubViewport? viewport)
    {
        _viewport = viewport;
    }

    internal void Clear()
    {
        foreach (var sprite in _sprites) sprite?.QueueFree();
        _sprites.Clear();
    }

    internal void Create(IReadOnlyList<Vector2I> enemyPositions, int tileSize)
    {
        foreach (var pos in enemyPositions)
        {
            var enemySprite = new Sprite2D();
            enemySprite.Texture = CreateColorTexture(Colors.Red, tileSize);
            enemySprite.Position = TileGeometry.CellCenter(pos, tileSize);
            enemySprite.ZIndex = 200;

            _viewport?.AddChild(enemySprite);
            _sprites.Add(enemySprite);
        }
    }

    internal void RemoveAt(Vector2I position, int tileSize)
    {
        var index = TileGeometry.IndexOfCell(_sprites.Select(sprite => sprite.Position).ToList(), position, tileSize);
        if (index < 0) return;

        _sprites[index].QueueFree();
        _sprites.RemoveAt(index);
    }

    private static ImageTexture CreateColorTexture(Color color, int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(color);
        return ImageTexture.CreateFromImage(image);
    }
}
