using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Tests.TestUtilities.Helpers;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>
/// The wiring between the world map's overlay nodes and the plain classes that decide what they draw: the biome
/// overlay puts one sprite on each cell that BiomeOverlayPlan tints, and the fog manager gives each cell a sprite whose
/// opacity follows the state FogGrid keeps. The decisions themselves are tested in UnitTests.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class WorldMapOverlayNodesTest
{
    private const int TileSize = 16;

    [TestCase]
    public static void TheBiomeOverlayDrawsASpriteAtTheCentreOfEachTintedCellOnly()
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
    public static async Task ClearingTheBiomeOverlayFreesItsSprites()
    {
        var parent = AutoFree(new Node2D())!;
        var overlay = new WorldMapBiomeOverlay(parent, TileSize);
        overlay.Render(MapOf(new[,] { { "tundra", "plains" } }));

        var sprites = parent.GetChildren().OfType<Sprite2D>().ToArray();

        overlay.Clear();

        AssertThat(sprites.Length).IsEqual(2);
        AssertThat(sprites.All(sprite => sprite.IsQueuedForDeletion())).IsTrue();
        await BoundedWait.ForQueuedFrees();
    }

    [TestCase]
    public static void TheFogManagerCoversEveryCellWithASpriteThatFollowsTheFogState()
    {
        var parent = AutoFree(new Node2D())!;
        var fog = new WorldMapFogManager(parent, TileSize);
        var changes = new List<int>();
        fog.VisibilityChanged += cells => changes.AddRange(cells);

        fog.Initialize(new Vector2I(2, 2));
        fog.UpdateVisibility(new HashSet<int> { 0, 1 }, new HashSet<int> { 1 });

        var opacities = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Modulate.A).ToArray();
        AssertThat(fog.SpriteCount).IsEqual(4);
        AssertThat(opacities).ContainsExactly(0.5f, 0f, 0.9f, 0.9f);
        AssertThat(parent.GetChildren().OfType<Sprite2D>().Last().Position)
            .IsEqual(new Vector2(TileSize + TileSize / 2, TileSize + TileSize / 2));
        AssertThat(fog.GetFogState(1)).IsEqual(FogState.Visible);
        AssertThat(changes.OrderBy(cell => cell).ToArray()).ContainsExactly(0, 1);
    }

    [TestCase]
    public static void RevealingAllClearsTheFogAndResettingPutsItBack()
    {
        var parent = AutoFree(new Node2D())!;
        var fog = new WorldMapFogManager(parent, TileSize);
        fog.Initialize(new Vector2I(2, 1));

        fog.RevealAll();
        var revealed = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Modulate.A).ToArray();
        fog.Reset();
        var covered = parent.GetChildren().OfType<Sprite2D>().Select(sprite => sprite.Modulate.A).ToArray();

        AssertThat(revealed).ContainsExactly(0f, 0f);
        AssertThat(covered).ContainsExactly(0.9f, 0.9f);
        AssertThat(fog.SeenCells.Count).IsEqual(0);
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
