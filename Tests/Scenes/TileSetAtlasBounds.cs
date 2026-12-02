using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace CardCleaner.Tests.Scenes;

/// <summary>
/// Finds tiles that Godot cannot create when it loads a tile set. Godot creates a tile set's tiles one by one as it
/// loads the file, and drops a tile that lies outside its atlas source's texture with three errors ("Cannot create
/// tile", then "has no tile at" twice). These helpers read the tile set text, and of each texture only its PNG header,
/// so no texture is loaded. <see cref="TileSetAtlasBoundsTest" /> runs them.
/// </summary>
internal static partial class TileSetAtlasBounds
{
    private static readonly string[] ScannedRoots = ["res://Scenes", "res://Data", "res://Assets"];

    private static readonly Vector2I DefaultRegionSize = new(16, 16);

    [GeneratedRegex(@"^\[ext_resource\b(?<attrs>.*)\]\s*$")]
    private static partial Regex ExtResourceLine();

    [GeneratedRegex(@"(?<key>\w+)=""(?<value>[^""]*)""")]
    private static partial Regex Attribute();

    [GeneratedRegex(@"^\[sub_resource type=""TileSetAtlasSource"" id=""(?<id>[^""]+)""\]")]
    private static partial Regex AtlasSourceHeader();

    [GeneratedRegex(@"^texture = ExtResource\(""(?<id>[^""]+)""\)")]
    private static partial Regex TextureLine();

    [GeneratedRegex(@"^(?<name>texture_region_size|margins|separation) = Vector2i\((?<x>-?\d+), (?<y>-?\d+)\)")]
    private static partial Regex VectorLine();

    [GeneratedRegex(@"^(?<x>\d+):(?<y>\d+)/(?<property>\S+) = ")]
    private static partial Regex TileLine();

    // Tile properties that make a tile cover more than its own cell, which this check does not model.
    [GeneratedRegex(@"^(size_in_atlas|animation_frames_count|animation_frame_[1-9]\d*/duration)$")]
    private static partial Regex WideTileProperty();

    [GeneratedRegex(@"^process/size_limit=(?<limit>\d+)", RegexOptions.Multiline)]
    private static partial Regex SizeLimitLine();

    /// <summary>One atlas source as its tile set file declares it.</summary>
    private sealed class AtlasSourceText(string id)
    {
        private readonly HashSet<Vector2I> _declared = [];

        internal string Id { get; } = id;

        internal string? TextureId { get; set; }

        internal Vector2I RegionSize { get; set; } = DefaultRegionSize;

        internal Vector2I Margins { get; set; }

        internal Vector2I Separation { get; set; }

        /// <summary>Every tile once, in the order the file first names it.</summary>
        internal List<Vector2I> Tiles { get; } = [];

        /// <summary>The first tile property this check does not model, as "x:y/property", or null.</summary>
        internal string? Unmodelled { get; set; }

        internal void Declare(Vector2I coords)
        {
            if (_declared.Add(coords))
                Tiles.Add(coords);
        }
    }

    /// <summary>A tile set file's ext_resource paths by id, and its atlas sources in file order.</summary>
    private sealed record TileSetText(Dictionary<string, string> ExternalPaths, List<AtlasSourceText> Sources);

    /// <summary>
    /// One line per atlas source of <paramref name="text" /> that Godot cannot load without errors: tiles outside the
    /// grid its texture holds, a texture whose size is unknown, or a tile property this check does not model.
    /// <paramref name="textureSize" /> gives a texture's pixel size by its res:// path, or null when it is unknown.
    /// </summary>
    internal static IEnumerable<string> Problems(string file, string text, Func<string, Vector2I?> textureSize)
    {
        var parsed = Parse(text);
        return parsed.Sources
            .Where(source => source.Tiles.Count > 0)
            .Select(source => ProblemOf(source, parsed.ExternalPaths, textureSize))
            .OfType<string>()
            .Select(problem => $"{file}: {problem}");
    }

    /// <summary>Every .tres and .tscn file under res://Scenes, res://Data and res://Assets that declares an atlas
    /// source, as absolute paths in ordinal order.</summary>
    internal static List<string> TileSetFiles()
    {
        return ScannedRoots
            .SelectMany(root => Directory.EnumerateFiles(
                ProjectSettings.GlobalizePath(root), "*.*", SearchOption.AllDirectories))
            .Where(path => path.EndsWith(".tres", StringComparison.Ordinal)
                || path.EndsWith(".tscn", StringComparison.Ordinal))
            .Where(path => File.ReadAllText(path).Contains("type=\"TileSetAtlasSource\"", StringComparison.Ordinal))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// The pixel size of the project's PNG at <paramref name="resPath" />, read from its header, or null when the file
    /// is missing or no PNG, or when its import shrinks it (process/size_limit), since Godot then uses another size.
    /// </summary>
    internal static Vector2I? ProjectTextureSize(string resPath)
    {
        var file = ProjectSettings.GlobalizePath(resPath);
        if (!File.Exists(file) || ImportLimitsSize(file + ".import"))
            return null;
        var header = new byte[24];
        using var stream = File.OpenRead(file);
        var read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        return read < header.Length ? null : PngSize(header);
    }

    /// <summary>The width and height in a PNG header (the signature, then the IHDR chunk), or null for other bytes.
    /// </summary>
    internal static Vector2I? PngSize(byte[] header)
    {
        ReadOnlySpan<byte> signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (header.Length < 24 || !header.AsSpan(0, 8).SequenceEqual(signature)
            || !header.AsSpan(12, 4).SequenceEqual("IHDR"u8))
            return null;
        return new Vector2I(
            BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16, 4)),
            BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20, 4)));
    }

    // An atlas source that has tiles: what keeps Godot from loading it without errors, or null when nothing does.
    private static string? ProblemOf(
        AtlasSourceText source, IReadOnlyDictionary<string, string> externalPaths, Func<string, Vector2I?> textureSize)
    {
        if (source.Unmodelled != null)
            return $"{source.Id}: this check does not model {source.Unmodelled}; extend TileSetAtlasBounds";
        var path = TexturePathOf(source, externalPaths);
        if (path == null)
            return $"{source.Id}: texture size unknown (no texture)";
        var size = textureSize(path);
        return size == null
            ? $"{source.Id}: texture size unknown ({path})"
            : OutsideTiles(source, path, size.Value);
    }

    private static string? TexturePathOf(AtlasSourceText source, IReadOnlyDictionary<string, string> externalPaths) =>
        source.TextureId == null ? null : externalPaths.GetValueOrDefault(source.TextureId);

    // The tiles of a source outside the grid its texture holds, as one line, or null when every tile is inside it.
    private static string? OutsideTiles(AtlasSourceText source, string path, Vector2I size)
    {
        var grid = GridSize(size, source);
        var outside = source.Tiles.Where(tile => tile.X >= grid.X || tile.Y >= grid.Y).ToList();
        if (outside.Count == 0)
            return null;
        return $"{source.Id} ({path}, {size.X} x {size.Y} px, "
            + $"{source.RegionSize.X} x {source.RegionSize.Y} px tiles): {outside.Count} tiles outside its "
            + $"{grid.X} x {grid.Y} grid, first at ({outside[0].X}, {outside[0].Y})";
    }

    // TileSetAtlasSource::get_atlas_grid_size of Godot 4.7.1 (scene/resources/2d/tile_set.cpp): the whole regions
    // that fit in the texture after the margins, with one separation between neighbours.
    private static Vector2I GridSize(Vector2I textureSize, AtlasSourceText source)
    {
        var region = source.RegionSize;
        var valid = textureSize - source.Margins;
        if (region.X <= 0 || region.Y <= 0 || valid.X < region.X || valid.Y < region.Y)
            return Vector2I.Zero;
        return Vector2I.One + (valid - region) / (region + source.Separation);
    }

    private static TileSetText Parse(string text)
    {
        var parsed = new TileSetText(new Dictionary<string, string>(StringComparer.Ordinal), []);
        AtlasSourceText? current = null;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.StartsWith('['))
            {
                current = OpenSection(line, parsed);
                continue;
            }

            if (current != null)
                ReadSourceLine(line, current);
        }

        return parsed;
    }

    // A section header: keeps an ext_resource's path under its id, and returns the atlas source it opens, if any.
    private static AtlasSourceText? OpenSection(string line, TileSetText parsed)
    {
        var external = ExtResourceLine().Match(line);
        if (external.Success)
        {
            var attributes = Attribute().Matches(external.Groups["attrs"].Value)
                .ToDictionary(a => a.Groups["key"].Value, a => a.Groups["value"].Value, StringComparer.Ordinal);
            if (attributes.TryGetValue("id", out var id) && attributes.TryGetValue("path", out var path))
                parsed.ExternalPaths[id] = path;
            return null;
        }

        var header = AtlasSourceHeader().Match(line);
        if (!header.Success)
            return null;
        var source = new AtlasSourceText(header.Groups["id"].Value);
        parsed.Sources.Add(source);
        return source;
    }

    // One property line inside an atlas source section.
    private static void ReadSourceLine(string line, AtlasSourceText source)
    {
        var tile = TileLine().Match(line);
        if (tile.Success)
        {
            ReadTileLine(tile, source);
            return;
        }

        var texture = TextureLine().Match(line);
        if (texture.Success)
        {
            source.TextureId = texture.Groups["id"].Value;
            return;
        }

        var vector = VectorLine().Match(line);
        if (vector.Success)
            SetVector(source, vector.Groups["name"].Value, new Vector2I(IntOf(vector, "x"), IntOf(vector, "y")));
    }

    private static void ReadTileLine(Match tile, AtlasSourceText source)
    {
        var coords = new Vector2I(IntOf(tile, "x"), IntOf(tile, "y"));
        source.Declare(coords);
        var property = tile.Groups["property"].Value;
        if (source.Unmodelled == null && WideTileProperty().IsMatch(property))
            source.Unmodelled = $"{coords.X}:{coords.Y}/{property}";
    }

    private static void SetVector(AtlasSourceText source, string name, Vector2I value)
    {
        switch (name)
        {
            case "texture_region_size":
                source.RegionSize = value;
                break;
            case "margins":
                source.Margins = value;
                break;
            default:
                source.Separation = value;
                break;
        }
    }

    private static int IntOf(Match match, string group) =>
        int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

    private static bool ImportLimitsSize(string importFile)
    {
        if (!File.Exists(importFile))
            return false;
        var limit = SizeLimitLine().Match(File.ReadAllText(importFile));
        return limit.Success && limit.Groups["limit"].Value != "0";
    }
}
