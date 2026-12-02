using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// Collection of variation groups with O(1) lookup by base name or tile ID.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix",
    Justification = "A keyed lookup of variation groups with its own AddGroup and Clear API; it is not an " +
                    "ICollection, and nothing treats it as one.")]
public class VariationGroupCollection
{
    private readonly Dictionary<string, VariationGroup> _groupsByBase = new();
    private readonly Dictionary<string, string> _tileToBase = new();

    /// <summary>
    /// Adds a variation group to the collection. A group already held under the same base name is replaced, and a
    /// tile id that only the replaced group listed is no longer found by <see cref="FindGroupContaining"/>.
    /// </summary>
    public void AddGroup(VariationGroup group)
    {
        if (_groupsByBase.TryGetValue(group.BaseName, out var replaced))
        {
            ForgetTilesOf(replaced);
        }

        _groupsByBase[group.BaseName] = group;

        foreach (var variant in group.Variants)
        {
            _tileToBase[variant.TileId] = group.BaseName;
        }
    }

    private void ForgetTilesOf(VariationGroup replaced)
    {
        foreach (var variant in replaced.Variants)
        {
            // ASSUMPTION (Low): a tile id that a group under another base name took over stays with that group,
            // which lists it; production gives each tile id one base name (VariationGroupBuilder).
            if (_tileToBase.GetValueOrDefault(variant.TileId) == replaced.BaseName)
            {
                _tileToBase.Remove(variant.TileId);
            }
        }
    }

    /// <summary>
    /// Gets a variation group by its base name (e.g., "grass").
    /// </summary>
    public VariationGroup? GetGroupByBaseName(string baseName)
    {
        return _groupsByBase.GetValueOrDefault(baseName);
    }

    /// <summary>
    /// Finds the variation group containing a specific tile ID.
    /// Returns null if the tile is not in any group.
    /// </summary>
    public VariationGroup? FindGroupContaining(string tileId)
    {
        if (_tileToBase.TryGetValue(tileId, out var baseName))
        {
            return _groupsByBase.GetValueOrDefault(baseName);
        }
        return null;
    }

    /// <summary>
    /// Gets all variants for a base name.
    /// </summary>
    public IReadOnlyList<VariantWeight> GetVariantsFor(string baseName)
    {
        var group = GetGroupByBaseName(baseName);
        return group?.Variants ?? System.Array.Empty<VariantWeight>();
    }

    /// <summary>
    /// Returns all variation groups.
    /// </summary>
    public IEnumerable<VariationGroup> GetAllGroups()
    {
        return _groupsByBase.Values;
    }

    /// <summary>
    /// Clears all groups from the collection.
    /// </summary>
    public void Clear()
    {
        _groupsByBase.Clear();
        _tileToBase.Clear();
    }

    /// <summary>
    /// Number of groups in the collection.
    /// </summary>
    public int Count => _groupsByBase.Count;
}
