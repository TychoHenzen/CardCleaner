using System;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Services;
using Godot;

namespace CardCleaner.Tests.TestUtilities.Fixtures;

/// <summary>
/// Generates a 3 by 3 grass map with one enemy at once, with no engine call, so a session test of either tier
/// reaches exploration and combat in a few steps. The enemy's cell follows the seed's parity.
/// </summary>
public sealed class SmallMapGenerator : IMapGenerator
{
    public Task<IGeneratedMap> GenerateAsync(
        MapGenerationConfig config,
        IProgress<float>? progress = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var map = new SimpleMapData
        {
            Size = new Vector2I(3, 3),
            PlayerStart = Vector2I.Zero,
            TileIds = new string[3, 3]
        };

        for (var y = 0; y < map.Size.Y; y++)
        {
            for (var x = 0; x < map.Size.X; x++)
            {
                map.TileIds[y, x] = "grass";
                map.PassableTiles.Add(new Vector2I(x, y));
            }
        }

        map.EnemyPositions.Add(new Vector2I((int)(config.Seed % 2) + 1, 2));
        progress?.Report(1.0f);
        return Task.FromResult<IGeneratedMap>(new SimpleGeneratedMap(map));
    }
}
