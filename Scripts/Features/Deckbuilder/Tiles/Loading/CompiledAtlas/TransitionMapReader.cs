using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading.CompiledAtlas;

/// <summary>The atlas coordinates a transition map names, or the message that says why it names none.</summary>
internal sealed record TransitionMapRead(IReadOnlyList<Vector2I>? Coordinates, string? Message);

/// <summary>Reads the atlas coordinates of every tile variant a transition map file names.</summary>
internal static class TransitionMapReader
{
    /// <summary>Reads the JSON <paramref name="readJson"/> returns; a failure to read or parse is a message.</summary>
    internal static TransitionMapRead Read(Func<string> readJson, JsonSerializerOptions jsonOptions)
    {
        TransitionMapData? transitionMap;
        try
        {
            transitionMap = JsonSerializer.Deserialize<TransitionMapData>(readJson(), jsonOptions);
        }
        catch (Exception ex)
        {
            return new TransitionMapRead(null, $"[CompiledAtlasLoader] Error loading transition map: {ex.Message}");
        }

        return transitionMap?.Transitions is { } transitions
            ? new TransitionMapRead(Coordinates(transitions), null)
            : new TransitionMapRead(null, "[CompiledAtlasLoader] Transition map has no transitions");
    }

    private static List<Vector2I> Coordinates(Dictionary<string, TransitionEntry> transitions)
    {
        var coordinates = new List<Vector2I>();
        // A null entry or variant ("key": null in the JSON) is skipped, so one bad row cannot fail the whole load.
        foreach (var entry in transitions.Values)
        foreach (var variantOptions in entry?.Variants ?? [])
        foreach (var variant in variantOptions ?? [])
        {
            if (variant != null)
                coordinates.Add(new Vector2I(variant.X, variant.Y));
        }

        return coordinates;
    }

    private sealed class TransitionMapData
    {
        [JsonInclude]
        [JsonPropertyName("transitions")]
        internal Dictionary<string, TransitionEntry>? Transitions { get; set; }
    }

    private sealed class TransitionEntry
    {
        [JsonInclude]
        [JsonPropertyName("variants")]
        internal VariantCoord[]?[]? Variants { get; set; }
    }

    private sealed class VariantCoord
    {
        [JsonInclude]
        [JsonPropertyName("x")]
        internal int X { get; set; }

        [JsonInclude]
        [JsonPropertyName("y")]
        internal int Y { get; set; }
    }
}
