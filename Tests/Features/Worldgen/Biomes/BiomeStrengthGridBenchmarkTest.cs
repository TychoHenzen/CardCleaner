using System.Diagnostics;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// Speed bound for sampling biome strength over a map. A Daily suite, because elapsed time depends on how busy the
/// machine is. The unit tier's BiomeStrengthGridTest checks what the sampling returns.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Daily")]
public class BiomeStrengthGridBenchmarkTest
{
    [TestCase]
    public static void Sample_75x75GridWithFiveBiomes_TakesUnder100ms()
    {
        var registry = new BiomeRegistry();
        for (var i = 0; i < 5; i++)
        {
            var affinity = new CardSignature(new[] { i * 0.2f, 0f, 0f, 0f, 0f, 0f, 0f, 0f });
            registry.Register(new BiomeDefinition($"biome_{i}", affinity, TilePool.Empty, TilePool.Empty));
        }

        var signature = new CardSignature();

        var stopwatch = Stopwatch.StartNew();
        var grid = BiomeStrengthGrid.Sample(new Vector2I(75, 75), (_, _) => signature, registry.ToBiomeSet());
        stopwatch.Stop();

        AssertThat(grid.BiomeCount).IsEqual(5);
        AssertThat(stopwatch.ElapsedMilliseconds).IsLess(100);
    }
}
