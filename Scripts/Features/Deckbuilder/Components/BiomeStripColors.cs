using System.Collections.Generic;
using Godot;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// The colour of each biome's strip in the biome distribution preview. Every biome the game ships has one, so no
/// strip draws in <see cref="Fallback"/>, the bright stand-in for an id this table does not know (#734). The table
/// holds only data, so a unit test can check it against the shipped catalog without the engine.
/// </summary>
internal static class BiomeStripColors
{
    /// <summary>The colour of a strip whose biome is not in the table. It looks like an error on purpose.</summary>
    internal static Color Fallback => Colors.Magenta;

    private static readonly Dictionary<string, Color> ByBiome = new()
    {
        { "plains", new Color(0.3f, 0.8f, 0.3f) },
        { "forest", new Color(0.1f, 0.5f, 0.1f) },
        { "desert", new Color(0.9f, 0.8f, 0.4f) },
        { "tundra", new Color(0.7f, 0.9f, 1.0f) },
        { "mountains", new Color(0.5f, 0.5f, 0.5f) },
        { "swamp", new Color(0.3f, 0.4f, 0.2f) },
        { "water", new Color(0.2f, 0.45f, 0.85f) },
        { "cave", new Color(0.5f, 0.3f, 0.15f) },
        { "volcanic", new Color(0.8f, 0.25f, 0.1f) },
        { "magical", new Color(0.65f, 0.3f, 0.85f) }
    };

    /// <summary>Gives the strip colour of a biome, and false when the table has none for it.</summary>
    internal static bool TryGet(string biomeId, out Color color) => ByBiome.TryGetValue(biomeId, out color);

    /// <summary>The strip colour of a biome, or <see cref="Fallback"/> when the table has none for it.</summary>
    internal static Color Of(string biomeId) => ByBiome.GetValueOrDefault(biomeId, Fallback);
}
