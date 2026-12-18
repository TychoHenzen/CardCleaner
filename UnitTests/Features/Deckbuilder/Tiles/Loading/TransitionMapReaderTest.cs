using System;
using System.Linq;
using System.Text.Json;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;
using Godot;

namespace CardCleaner.Tests.Features.Deckbuilder.Tiles.Loading;

/// <summary>The atlas coordinates a transition map names, and the message for a map that names none.</summary>
[TestSuite]
public class TransitionMapReaderTest
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    [TestCase]
    public static void EveryVariantOfEveryTransitionIsListed()
    {
        const string json = """
            { "transitions": {
                "a": { "variants": [ [ {"x": 1, "y": 2}, {"x": 3, "y": 4} ], [ {"x": 5, "y": 6} ] ] },
                "b": { "variants": [ [ {"x": 7, "y": 8} ] ] } } }
            """;

        var read = TransitionMapReader.Read(() => json, Options);

        AssertThat(read.Message).IsNull();
        AssertThat(read.Coordinates!.ToArray()).ContainsExactly(
            new Vector2I(1, 2), new Vector2I(3, 4), new Vector2I(5, 6), new Vector2I(7, 8));
    }

    [TestCase]
    public static void ANullEntryOrVariantIsSkippedSoOneBadRowCannotFailTheLoad()
    {
        const string json = """
            { "transitions": { "a": null, "b": { "variants": [ null, [ null, {"x": 1, "y": 1} ] ] } } }
            """;

        var read = TransitionMapReader.Read(() => json, Options);

        AssertThat(read.Coordinates!.ToArray()).ContainsExactly(new Vector2I(1, 1));
    }

    [TestCase]
    public static void AMapWithoutTransitionsSaysSo()
    {
        var read = TransitionMapReader.Read(() => "{}", Options);

        AssertThat(read.Coordinates).IsNull();
        AssertThat(read.Message).IsEqual("[CompiledAtlasLoader] Transition map has no transitions");
    }

    [TestCase]
    public static void BrokenJsonGivesTheParseErrorAsAMessage()
    {
        var read = TransitionMapReader.Read(() => "{ not json", Options);

        AssertThat(read.Coordinates).IsNull();
        AssertThat(read.Message!).StartsWith("[CompiledAtlasLoader] Error loading transition map: ");
    }

    [TestCase]
    public static void AFileThatCannotBeReadGivesTheErrorAsAMessage()
    {
        var read = TransitionMapReader.Read(() => throw new InvalidOperationException("disk gone"), Options);

        AssertThat(read.Message).IsEqual("[CompiledAtlasLoader] Error loading transition map: disk gone");
    }
}
