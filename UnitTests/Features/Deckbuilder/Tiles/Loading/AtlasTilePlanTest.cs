using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// The transition tiles of the compiled atlas wait until a cell shows them, when they lie inside the texture and no
/// tile exists there yet. A tile outside the texture is never created.
/// </summary>
[TestSuite]
public class AtlasTilePlanTest
{
    private static readonly Vector2I Region = new(16, 16);
    private static readonly Vector2I Texture = new(64, 32);

    [TestCase]
    public static void AnInBoundsCoordinateWithoutATileIsDeferredAndOneWithATileIsCounted()
    {
        Vector2I[] coordinates = [new(0, 0), new(1, 1), new(3, 1)];

        var (deferred, alreadyTiles) = AtlasTilePlan.Defer(
            coordinates, coords => coords == new Vector2I(1, 1), Region, Texture);

        AssertThat(deferred.Count).IsEqual(2);
        AssertThat(deferred.Contains(new Vector2I(0, 0))).IsTrue();
        AssertThat(deferred.Contains(new Vector2I(3, 1))).IsTrue();
        AssertThat(alreadyTiles).IsEqual(1);
    }

    [TestCase]
    public static void ACoordinateOutsideTheTextureIsNeitherDeferredNorCounted()
    {
        Vector2I[] coordinates = [new(4, 0), new(0, 2), new(-1, 0)];

        var (deferred, alreadyTiles) = AtlasTilePlan.Defer(coordinates, _ => true, Region, Texture);

        AssertThat(deferred.Count).IsEqual(0);
        AssertThat(alreadyTiles).IsEqual(0);
    }

    [TestCase]
    public static void ATileStartsInsideTheTextureWhenItsFirstPixelIs()
    {
        AssertThat(AtlasTilePlan.InsideTexture(new Vector2I(3, 1), Region, Texture)).IsTrue();
        AssertThat(AtlasTilePlan.InsideTexture(new Vector2I(4, 1), Region, Texture)).IsFalse();
        AssertThat(AtlasTilePlan.InsideTexture(new Vector2I(3, 2), Region, Texture)).IsFalse();
    }

    [TestCase]
    public static void TheLogMessagesNameTheCountsAndTheRowsInvolved()
    {
        AssertThat(AtlasTilePlan.DeferredMessage(12))
            .IsEqual("[CompiledAtlasLoader] Deferred 12 additional tiles from transition_map until a cell shows them");
        AssertThat(AtlasTilePlan.TransitionCountsMessage(5, 2))
            .IsEqual("[CompiledAtlasLoader] Transition tiles: 5 deferred, 2 already mapped tiles");
        AssertThat(AtlasTilePlan.MappedCountsMessage(7, 1))
            .IsEqual("[CompiledAtlasLoader] Created 7 tiles from atlas_mapping, skipped 1 existing");
        AssertThat(AtlasTilePlan.NullRowMessage("grass", "0,0")).IsEqual(
            "[CompiledAtlasLoader] atlas_mapping source \"grass\", key \"0,0\" is null; no tile was created for it");
        AssertThat(AtlasTilePlan.RefusedTileMessage("grass", "0,0", new Vector2I(1, 2), new Vector2I(3, 4))).IsEqual(
            "[CompiledAtlasLoader] Godot created no tile at (1, 2) size (3, 4) " +
            "for atlas_mapping source \"grass\", key \"0,0\"");
    }
}
