using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Features.Card.Models;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using CardCleaner.Scripts.Features.Worldgen.Wfc;
using CardCleaner.Tests.Mocks;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Wfc;

/// <summary>
/// A cell of the grid map's top layer draws a decoration as often from a catalog that holds more grounds (#733). Each
/// tile with no auto-tile variants is one choice to draw no decoration, so before the grounds of
/// <see cref="NoDecorationBaseline"/> held the odds of none, every ground a catalog gained made a decoration less
/// likely in every cell of every biome. A map of one cell has no neighbor to bias its draw, so the share of seeds that
/// draw a decoration is the cell's odds. The catalog holds baseline grounds, and the extra ones do not carry baseline
/// ids.
/// </summary>
[TestSuite]
public class NoDecorationOddsTest
{
    private const int Seeds = 1000;
    private const float ThreePercentagePoints = 0.03f;
    private static readonly string[] Decorations = { "bush", "hedge", "mound", "rocks", "tuft", "stones" };
    private static readonly string[] BaselineGrounds = NoDecorationBaseline.GroundIds.Take(24).ToArray();

    private static readonly Lazy<float> ShareWithoutExtras = new(() => DecoratedShare(Catalog(extraGrounds: 0)));

    [TestCase]
    public static void TenMoreGroundsLeaveTheOddsOfADecorationWhereTheyWere()
    {
        // Six decorations against 24 grounds of weight 1 make about one cell in five, or the comparison says nothing.
        AssertThat(ShareWithoutExtras.Value).IsGreater(0.1f);
        AssertFloat(DecoratedShare(Catalog(extraGrounds: 10)))
            .IsEqualApprox(ShareWithoutExtras.Value, ThreePercentagePoints);
    }

    [TestCase]
    public static void TwentyMoreGroundsOfTheBiomeLeaveThemThereToo()
    {
        // Each of these weighs 3 in the meadow, where a baseline ground weighs 1.
        AssertFloat(DecoratedShare(Catalog(extraGrounds: 20, restrictedTo: "meadow")))
            .IsEqualApprox(ShareWithoutExtras.Value, ThreePercentagePoints);
    }

    // Each seed is a map of its own, so the seeds are shared between the cores, each worker with its own generator.
    private static float DecoratedShare(TileCatalogData catalog)
    {
        var meadow = new BiomeDefinition("meadow", new CardSignature(), TilePool.Empty, TilePool.Empty)
        {
            ForegroundTiles = new HashSet<string>(Decorations)
        };
        var biomes = BiomeSet.From(new[] { meadow });

        var decorated = 0;
        var failed = 0;
        Parallel.For(1, Seeds + 1, () => CreateGenerator(catalog), (seed, _, generator) =>
        {
            var result = generator.GenerateMultiBiome(
                biomes, _ => meadow, Vector2I.One, (ulong)seed, new FullStrength(),
                biomeLists: BiomeListLayer.Foreground);

            if (!result.Success)
                Interlocked.Increment(ref failed);
            else if (Decorations.Contains(result.TileIds![0, 0]))
                Interlocked.Increment(ref decorated);
            return generator;
        }, _ => { });

        AssertThat(failed).IsEqual(0);
        return decorated / (float)Seeds;
    }

    private static WfcMapGenerator CreateGenerator(TileCatalogData catalog)
    {
        var generator = WfcMapGenerator.Factory.Build(Array.Empty<(string, string)>(), catalog);
        generator.EnableConnectivity = false;
        return generator;
    }

    private static TileCatalogData Catalog(int extraGrounds, string? restrictedTo = null)
    {
        var registry = new MockTileRegistry();
        var autoTile = new TileDefinitionOptions { AutoTileVariants = new Vector2I?[16] };
        foreach (var id in Decorations)
            registry.RegisterTile(new TileDefinition(id, id, TilePassability.Passable, Vector2I.Zero, autoTile));

        foreach (var id in BaselineGrounds)
            registry.RegisterTile(new TileDefinition(id, id, TilePassability.Passable, Vector2I.Zero));

        var extra = new TileDefinitionOptions
        {
            AllowedBiomes = restrictedTo == null ? null : new HashSet<string> { restrictedTo }
        };
        for (var i = 0; i < extraGrounds; i++)
        {
            var id = $"extra_ground_{i}";
            registry.RegisterTile(new TileDefinition(id, id, TilePassability.Passable, Vector2I.Zero, extra));
        }

        return TileCatalogData.From(registry);
    }

    // The meadow is fully present everywhere, so a ground that belongs to it weighs 3 and any other weighs 1.
    private sealed class FullStrength : IBiomeStrengthField
    {
        public float GetStrength(Vector2I position, string biomeId) => 1f;
    }
}
