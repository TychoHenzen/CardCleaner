using System.Linq;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The biome overlay tints a cell in the color of its biome. A biome with no color in the overlay's table gets no tint
/// at all, so its own ground art shows as the player is meant to see it: the water biome's shallow water was drawn
/// under a magenta stand-in before (#712).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WorldMapBiomeOverlayTest
{
    private const int TileSize = 16;

    [TestCase]
    public static void ABiomeWithoutAColorGetsNoTintAndAListedOneStillDoes()
    {
        var parent = AutoFree(new Node2D())!;
        var overlay = new WorldMapBiomeOverlay(parent, TileSize);
        var biomes = new[,] { { "tundra", "water" }, { "plains", "cave" } };

        overlay.Render(MapOf(biomes));

        var tinted = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Position).ToArray();
        AssertThat(tinted.Length).IsEqual(2);
        AssertThat(tinted).Contains(new Vector2(TileSize / 2, TileSize / 2));
        AssertThat(tinted).Contains(new Vector2(TileSize / 2, TileSize + TileSize / 2));
    }

    [TestCase]
    public static void AMapOfUnlistedBiomesGetsNoTintAtAll()
    {
        var parent = AutoFree(new Node2D())!;
        var overlay = new WorldMapBiomeOverlay(parent, TileSize);

        overlay.Render(MapOf(new[,] { { "water", "water" }, { "volcanic", "magical" } }));

        AssertThat(parent.GetChildren().OfType<Sprite2D>().Count()).IsEqual(0);
    }

    private static IGridMap MapOf(string[,] biomes)
    {
        var map = Substitute.For<IGridMap>();
        map.Size.Returns(new Vector2I(biomes.GetLength(1), biomes.GetLength(0)));
        map.BiomeMap.Returns(biomes);
        map.GetBiomeAt(Arg.Any<Vector2I>()).Returns(call =>
        {
            var cell = call.Arg<Vector2I>();
            return biomes[cell.Y, cell.X];
        });
        return map;
    }
}
