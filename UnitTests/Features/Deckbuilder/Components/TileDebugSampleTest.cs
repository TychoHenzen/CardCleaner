using System.Linq;
using CardCleaner.Scripts.Core.Enumeration;
using CardCleaner.Scripts.Core.Interfaces;
using CardCleaner.Scripts.Features.Deckbuilder.Components;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;
using CardCleaner.Tests.Mocks;
using Godot;
using NSubstitute;

namespace CardCleaner.Tests.Features.Deckbuilder.Components;

/// <summary>The lines the world map logs once about the registry's tiles and the first ten tiles of the map.</summary>
[TestSuite]
public class TileDebugSampleTest
{
    [TestCase]
    public static void ARegistryAndAMapGiveTheHeaderTheRegisteredTilesAndTheSample()
    {
        var registry = new MockTileRegistry();
        registry.RegisterTile(new TileDefinition("grass", "Grass", TilePassability.Passable, new Vector2I(1, 2)));
        var map = Map(2, 1, "grass");

        var lines = TileDebugSample.Lines(registry, true, map, new TileRenderInfoResolver(registry));

        AssertThat(lines.ToArray()).ContainsExactly(
            "[TILE DEBUG] === Tile Rendering Debug ===",
            "[TILE DEBUG] TileRegistry available: True",
            "[TILE DEBUG] TerrainLayer available: True",
            "[TILE DEBUG] Registered: id='grass' sourceId=4 atlas=(1, 2) passable=True",
            "[TILE DEBUG] Map[0,0] = 'grass' -> sourceId=4 atlas=(1, 2)",
            "[TILE DEBUG] Map[1,0] = 'grass' -> sourceId=4 atlas=(1, 2)");
    }

    [TestCase]
    public static void OnlyTheFirstTenMapTilesAreSampled()
    {
        var lines = TileDebugSample.Lines(null, false, Map(5, 5, "wall"), new TileRenderInfoResolver(null));

        AssertThat(lines.Count(line => line.Contains("Map["))).IsEqual(10);
        AssertThat(lines[1]).IsEqual("[TILE DEBUG] TileRegistry available: False");
        AssertThat(lines[2]).IsEqual("[TILE DEBUG] TerrainLayer available: False");
    }

    private static IGridMap Map(int width, int height, string tileId)
    {
        var map = Substitute.For<IGridMap>();
        map.Size.Returns(new Vector2I(width, height));
        map.GetTileId(Arg.Any<Vector2I>()).Returns(tileId);
        return map;
    }
}
