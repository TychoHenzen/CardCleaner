using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CardCleaner.Scripts.Core.Services;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;
using CardCleaner.Scripts.Features.Worldgen.AutoTiling;
using CardCleaner.Scripts.Features.Worldgen.Biomes;
using Godot;

namespace CardCleaner.Tests.Features.Worldgen.Biomes;

/// <summary>
/// The grounds on the forest and mountains lists are art of their own (#711): the compiled atlas holds each of them
/// as a ground the renderer can draw, and the cell it draws is not the art of a plain grass, dirt or sand ground.
/// Forest grounds are leafy green and mountain grounds are grey, which a player reads as moss and as rock.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BiomeGroundArtTest
{
    private const string AtlasPath = "res://Data/CompiledAtlas/terrain_atlas.png";
    private const int CellSize = 16;

    // A grey cell has its strongest and weakest channel within this share of the strongest one.
    private const float GreyShare = 0.15f;

    private static readonly CompiledTransitionResolver Resolver = new(new GodotAssetPaths());
    private static readonly Image Atlas = Image.LoadFromFile(ProjectSettings.GlobalizePath(AtlasPath));

    private static BiomeSet Biomes()
    {
        var registry = new BiomeRegistry();
        registry.RegisterDefaultBiomes(new GodotAssetPaths());
        return registry.ToBiomeSet();
    }

    private static List<string> GroundsOf(string biomeId) =>
        Biomes().Get(biomeId)!.PassableTiles.GetAllTileIds().ToList();

    /// <summary>The cell the renderer draws for a ground with no neighbour of another terrain.</summary>
    private static Image CellOf(string groundId)
    {
        var coords = Resolver.ResolveSolidFill(groundId);
        AssertThat(coords.HasValue)
            .OverrideFailureMessage($"{groundId} has no solid fill in the compiled atlas")
            .IsTrue();
        return Atlas.GetRegion(new Rect2I(coords!.Value.X * CellSize, coords.Value.Y * CellSize, CellSize, CellSize));
    }

    private static Color MeanOf(Image cell)
    {
        float r = 0, g = 0, b = 0;
        for (var y = 0; y < CellSize; y++)
        for (var x = 0; x < CellSize; x++)
        {
            var pixel = cell.GetPixel(x, y);
            AssertThat(pixel.A).IsEqual(1f);
            r += pixel.R;
            g += pixel.G;
            b += pixel.B;
        }

        var count = CellSize * CellSize;
        return new Color(r / count, g / count, b / count);
    }

    /// <summary>The plain grass, dirt and sand grounds of the loaded catalog.</summary>
    private static List<string> PlainGrounds() =>
        TileCatalogData.From(TileCatalogLoad.Load(new GodotAssetPaths(), new CompiledAtlasSource())).TileIds
            .Where(id => Regex.IsMatch(id, "^base_(grass|dirt|sand)\\d+$")).ToList();

    [TestCase]
    public static void EveryForestAndMountainGroundIsInTheCompiledAtlas()
    {
        foreach (var id in GroundsOf("forest").Concat(GroundsOf("mountains")))
            AssertThat(CellOf(id).GetWidth()).IsEqual(CellSize);
    }

    [TestCase]
    public static void NoForestOrMountainGroundIsTheArtOfAPlainGround()
    {
        var plain = PlainGrounds();
        AssertThat(plain.Count).IsGreater(0);
        var plainCells = plain.Select(id => CellOf(id).GetData()).ToList();

        foreach (var id in GroundsOf("forest").Concat(GroundsOf("mountains")))
        {
            var data = CellOf(id).GetData();
            AssertThat(plainCells.Any(plainData => plainData.SequenceEqual(data)))
                .OverrideFailureMessage($"{id} draws the same art as a plain grass, dirt or sand ground")
                .IsFalse();
        }
    }

    [TestCase]
    public static void ForestGroundsAreLeafyGreenAndMountainGroundsAreGrey()
    {
        foreach (var id in GroundsOf("forest"))
        {
            var mean = MeanOf(CellOf(id));
            AssertThat(mean.G > mean.R && mean.G > mean.B)
                .OverrideFailureMessage($"{id} is not green (mean {mean})")
                .IsTrue();
        }

        foreach (var id in GroundsOf("mountains"))
        {
            var mean = MeanOf(CellOf(id));
            var strongest = Mathf.Max(mean.R, Mathf.Max(mean.G, mean.B));
            var weakest = Mathf.Min(mean.R, Mathf.Min(mean.G, mean.B));
            AssertThat((strongest - weakest) / strongest)
                .OverrideFailureMessage($"{id} is not grey (mean {mean})")
                .IsLess(GreyShare);
        }
    }
}
