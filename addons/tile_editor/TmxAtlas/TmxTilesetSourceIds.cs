#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Godot;

namespace CardCleaner.Addons.TileEditor;

/// <summary>
/// The source id of each tileset file: the <c>firstgid</c> the map files that reference it give it. The game loads its
/// tiles through such a map (<c>TiledTilesetLoader</c> gives every tile its tileset's firstgid as source id) and looks
/// a tile up in <c>atlas_mapping.json</c> under that id, so the compiler files each tileset's tiles under it too.
/// </summary>
internal static class TmxTilesetSourceIds
{
    // Tiled writes a firstgid on every tileset reference; the game's loader falls back to 1 when it is missing.
    private const int DefaultFirstGid = 1;

    /// <summary>
    /// Reads the tileset references of the given map files. The key is the full path of the referenced <c>.tsx</c>
    /// and the value its firstgid. When two maps reference one tileset, the map that comes first in
    /// <paramref name="tmxPaths"/> decides. A map that cannot be read is reported and skipped.
    /// </summary>
    internal static Dictionary<string, int> Read(IEnumerable<string> tmxPaths)
    {
        // ASSUMPTION: a tileset is told apart by its full path ignoring case, the way the Windows dev machine and
        // the game's own loader (which resolves the same relative path) name one file; two tilesets of one folder
        // never differ by case alone.
        var sourceIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var tmxPath in tmxPaths)
            AddReferences(sourceIds, tmxPath);

        return sourceIds;
    }

    private static void AddReferences(Dictionary<string, int> sourceIds, string tmxPath)
    {
        try
        {
            var map = XDocument.Load(tmxPath).Root;
            if (map == null || map.Name != "map")
            {
                GD.PrintErr($"[TmxAtlasCompiler] Not a map, so no tileset numbers read from {tmxPath}");
                return;
            }

            var tmxDirectory = Path.GetDirectoryName(Path.GetFullPath(tmxPath)) ?? "";
            foreach (var reference in map.Elements("tileset"))
            {
                var source = reference.Attribute("source")?.Value;
                if (string.IsNullOrEmpty(source))
                    continue;

                var tsxPath = Path.GetFullPath(Path.Combine(tmxDirectory, source));
                sourceIds.TryAdd(tsxPath, ReadFirstGid(reference));
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[TmxAtlasCompiler] Failed to read the tileset numbers of {tmxPath}: {ex.Message}");
        }
    }

    private static int ReadFirstGid(XElement reference)
        => int.TryParse(
            reference.Attribute("firstgid")?.Value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var firstGid)
            ? firstGid
            : DefaultFirstGid;
}
#endif
