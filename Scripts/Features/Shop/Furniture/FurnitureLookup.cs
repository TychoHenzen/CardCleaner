using System;
using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Shop.Furniture;

/// <summary>Finds a catalog row by its id, the way the furniture and box catalogs both do.</summary>
public static class FurnitureLookup
{
    /// <summary>The first item whose id is exactly <paramref name="id" />, or null.</summary>
    public static T? Find<T>(IEnumerable<T> items, Func<T, string> idOf, string id)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(idOf);
        foreach (var item in items)
        {
            if (string.Equals(idOf(item), id, StringComparison.Ordinal))
                return item;
        }

        return null;
    }
}
