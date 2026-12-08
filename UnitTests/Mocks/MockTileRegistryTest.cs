using System.Linq;

namespace CardCleaner.Tests.Mocks;

/// <summary>
/// Pins what the helpers of MockTileRegistry make, so a suite that builds its tiles from the mock gets the tiles
/// the helper names promise.
/// </summary>
[TestSuite]
public class MockTileRegistryTest
{
    [TestCase]
    public static void TestTilesCountDirtAndRockAsTheOnlyGapTiles()
    {
        var registry = MockTileRegistry.CreateWithTestTiles();

        AssertBool(registry.IsGapTile("dirt")).IsTrue();
        AssertBool(registry.IsGapTile("rock")).IsTrue();
        AssertThat(registry.GetGapTiles().Select(tile => tile.Id).ToArray())
            .ContainsExactlyInAnyOrder("dirt", "rock");
    }
}
