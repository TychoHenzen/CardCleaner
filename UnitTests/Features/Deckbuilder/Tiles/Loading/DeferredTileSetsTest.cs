using System.Collections.Generic;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>A deferred transition tile is created once: the first take of its coordinates is the only one.</summary>
[TestSuite]
public class DeferredTileSetsTest
{
    [TestCase]
    public static void ACoordinateWaitsUntilItIsTakenAndIsTakenOnce()
    {
        var deferred = DeferredTileSets.Create([new Vector2I(1, 2)]);

        AssertThat(deferred.Contains(new Vector2I(1, 2))).IsTrue();
        AssertThat(deferred.Take(new Vector2I(1, 2))).IsTrue();
        AssertThat(deferred.Contains(new Vector2I(1, 2))).IsFalse();
        AssertThat(deferred.Take(new Vector2I(1, 2))).IsFalse();
    }

    [TestCase]
    public static void ACoordinateThatNeverWaitedIsNotTaken()
    {
        var deferred = DeferredTileSets.Create(new HashSet<Vector2I>());

        AssertThat(deferred.Take(new Vector2I(9, 9))).IsFalse();
    }
}
