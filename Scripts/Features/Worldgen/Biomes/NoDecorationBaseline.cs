using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Worldgen.Biomes;

/// <summary>
/// The grounds whose weight sets the odds that a cell of the grid map's top layer draws no decoration (#733). They are
/// the 49 tiles with no auto-tile variants that the game's catalog held when the owner chose to keep the amount of
/// decoration each biome had. A ground added later is not in this set: it shares the odds these grounds give and does
/// not add to them, so a new ground no longer thins the decorations of every biome.
/// </summary>
/// <remarks>
/// A tile that is renamed or removed from the catalog leaves this set, and the odds of no decoration fall with it, so
/// <c>NoDecorationBaselineTest</c> fails when an id here names no ground of the game's catalog.
/// </remarks>
public static class NoDecorationBaseline
{
    public static IReadOnlySet<string> GroundIds { get; } = new HashSet<string>
    {
        "base_grass1", "base_grass2", "base_grass3", "base_grass4", "base_grass5", "base_grass6",
        "base_grass7", "base_grass8", "base_grass9", "base_grass10", "base_grass11", "base_grass12",
        "base_dirt1", "base_dirt2", "base_dirt3", "base_dirt4", "base_dirt5", "base_dirt6",
        "base_sand1", "base_sand2", "base_sand3",
        "rock_gravel", "rock_slate", "rock_flint", "rock_shale",
        "base_snow1", "base_snow2", "base_snow3", "base_snow4",
        "base_water1", "base_water2", "base_water3",
        "forest_moss", "forest_deep_moss", "forest_leaf_litter", "forest_dark_leaves",
        "marsh_moss_a", "marsh_moss_b", "marsh_mud_a", "marsh_mud_b",
        "dream_mauve", "dream_violet",
        "base_cave1", "base_cave2", "base_cave3", "base_basalt1",
        "base_lava1", "base_lava2", "base_lava3"
    };
}
