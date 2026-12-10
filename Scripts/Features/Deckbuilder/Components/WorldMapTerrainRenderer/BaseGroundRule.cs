using System.Collections.Generic;
using System.Linq;
using CardCleaner.Scripts.Features.Deckbuilder.Tiles;

namespace CardCleaner.Scripts.Features.Deckbuilder.Components;

/// <summary>
/// Picks the ground a dual-grid visual tile shows under its auto-tile, from the grounds of its four corner cells.
/// </summary>
internal static class BaseGroundRule
{
    /// <summary>
    /// A walkable ground beats a blocked one, so a lone walkable cell shows as a patch two cells wide and a lone
    /// blocked cell in walkable ground does not show. Between two grounds that are both walkable or both blocked, the
    /// one on more of the four cells wins, then the higher Dominance (the tile data's "higher renders on top"), then
    /// the id that sorts first, so the pick never depends on which corner comes first. Empty corners and ids the
    /// registry does not know count for nothing; null means no corner has a ground.
    /// </summary>
    internal static string? Pick(IReadOnlyList<string> corners, ITileRegistry registry)
    {
        Candidate? best = null;
        foreach (var corner in corners)
        {
            if (string.IsNullOrEmpty(corner))
                continue;

            var tile = registry.GetTile(corner);
            if (tile == null)
                continue;

            var candidate = new Candidate(corner, tile, corners.Count(other => other == corner));
            if (best == null || candidate.Covers(best.Value))
                best = candidate;
        }

        return best?.Id;
    }

    private readonly record struct Candidate(string Id, TileDefinition Tile, int Count)
    {
        public bool Covers(Candidate other)
        {
            if (Tile.IsPassable != other.Tile.IsPassable)
                return Tile.IsPassable;
            if (Count != other.Count)
                return Count > other.Count;
            if (Tile.Dominance != other.Tile.Dominance)
                return Tile.Dominance > other.Tile.Dominance;
            return string.CompareOrdinal(Id, other.Id) < 0;
        }
    }
}
