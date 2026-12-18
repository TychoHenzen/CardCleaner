using System.Collections.Generic;

namespace CardCleaner.Scripts.Features.Deckbuilder.Tiles.Loading;

/// <summary>
/// One built value for each mapping file, so a value built for another mapping (a test's) never replaces the
/// game's. A mapping path of null is the default mapping file.
/// </summary>
internal sealed class MappingTileSetCache<T> where T : class
{
    private readonly Dictionary<string, T> _byMapping = new();
    private readonly string _defaultMappingPath;

    internal MappingTileSetCache(string defaultMappingPath)
    {
        _defaultMappingPath = defaultMappingPath;
    }

    internal string KeyOf(string? mappingPath) => mappingPath ?? _defaultMappingPath;

    internal T? Find(string? mappingPath) => _byMapping.GetValueOrDefault(KeyOf(mappingPath));

    internal void Store(string? mappingPath, T value) => _byMapping[KeyOf(mappingPath)] = value;

    internal IEnumerable<T> All => _byMapping.Values;

    internal void Clear() => _byMapping.Clear();
}
