#if TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using CardCleaner.Addons.TileEditor;
using Godot;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// A scratch folder under <c>user://</c> that holds small tilesets (one colour each), the map that references them and
/// the compiler's output folders, so a test compiles an atlas without touching <c>Data/</c>. Disposing deletes it.
/// </summary>
internal sealed class TmxAtlasScratch : IDisposable
{
    public const int TileSize = 16;

    private const string SheetSize = "32";

    private static readonly string[] OutputFiles = ["terrain_atlas.png", "atlas_mapping.json", "transition_map.json"];

    private readonly string _userFolder = $"user://tmx-atlas-{Guid.NewGuid():N}";

    public TmxAtlasScratch()
    {
        AbsoluteFolder = ProjectSettings.GlobalizePath(_userFolder);
        Directory.CreateDirectory(AbsoluteFolder);
    }

    public string AbsoluteFolder { get; }

    private string OutputUserFolder => $"{_userFolder}/compiled";

    /// <summary>The full path of the folder the compiler writes to.</summary>
    public string OutputFolder => ProjectSettings.GlobalizePath(OutputUserFolder);

    /// <summary>
    /// Writes a 2 x 2 sheet of one colour and a tileset file for it with a ground (a tile with a type) at each of the
    /// given tile ids, and returns the tileset's full path.
    /// </summary>
    public string AddTileset(string name, Color color, params int[] groundTileIds)
    {
        var sheet = Image.CreateEmpty(TileSize * 2, TileSize * 2, false, Image.Format.Rgba8);
        sheet.Fill(color);
        var sheetPath = Path.Combine(AbsoluteFolder, $"{name}.png");
        if (sheet.SavePng(sheetPath) != Error.Ok)
            throw new IOException($"Could not write {sheetPath}");

        var tiles = string.Concat(groundTileIds.Select(id => $"<tile id=\"{id}\" type=\"{name}_ground_{id}\"/>"));
        var tsxPath = Path.Combine(AbsoluteFolder, $"{name}.tsx");
        File.WriteAllText(
            tsxPath,
            $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><tileset version=\"1.10\" name=\"{name}\" "
            + $"tilewidth=\"{TileSize}\" tileheight=\"{TileSize}\" tilecount=\"4\" columns=\"2\">"
            + $"<image source=\"{name}.png\" width=\"{SheetSize}\" height=\"{SheetSize}\"/>{tiles}</tileset>");
        return tsxPath;
    }

    /// <summary>Writes a map that references each tileset under its firstgid and returns the map's full path.</summary>
    public string AddMap(params (string TsxPath, int FirstGid)[] tilesets)
    {
        var references = string.Concat(tilesets.Select(tileset =>
            $"<tileset firstgid=\"{tileset.FirstGid}\" source=\"{Path.GetFileName(tileset.TsxPath)}\"/>"));
        var tmxPath = Path.Combine(AbsoluteFolder, "map.tmx");
        File.WriteAllText(
            tmxPath,
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?><map version=\"1.10\" orientation=\"orthogonal\" "
            + $"width=\"1\" height=\"1\" tilewidth=\"{TileSize}\" tileheight=\"{TileSize}\">{references}</map>");
        return tmxPath;
    }

    /// <summary>Writes a map file that is not XML, so the compiler cannot read it, and returns its full path.</summary>
    public string AddUnreadableMap()
    {
        var tmxPath = Path.Combine(AbsoluteFolder, "unreadable.tmx");
        File.WriteAllText(tmxPath, "<map version=\"1.10\"><tileset firstgid=\"1\" source=");
        return tmxPath;
    }

    /// <summary>
    /// Compiles the tilesets into the scratch folder's output folder, over what an earlier compile wrote there, and
    /// returns the folder's full path. The mapping names the output folder, so a test that compares two compiles
    /// compiles both into this one folder.
    /// </summary>
    public string Compile(string[] tsxFiles, string[] tmxFiles)
    {
        var result = TryCompile(tsxFiles, tmxFiles);
        if (!result.Success)
            throw new InvalidOperationException(result.Message);

        return OutputFolder;
    }

    /// <summary>Compiles as <see cref="Compile" /> does, and returns the result whether or not it succeeded.</summary>
    public TmxCompilationResult TryCompile(string[] tsxFiles, string[] tmxFiles)
        => new TmxAtlasCompiler(OutputUserFolder).Compile(tsxFiles, tmxFiles, TileSize);

    /// <summary>The SHA-256 of each file the compiler wrote, by file name.</summary>
    public static Dictionary<string, string> HashesOfOutput(string outputFolder)
        => OutputFiles.ToDictionary(
            file => file,
            file => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(outputFolder, file)))));

    public void Dispose()
    {
        if (Directory.Exists(AbsoluteFolder))
            Directory.Delete(AbsoluteFolder, recursive: true);
    }
}
#endif
