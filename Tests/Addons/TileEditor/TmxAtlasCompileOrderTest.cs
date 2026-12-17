#if TOOLS
using System.Linq;
using Godot;

namespace CardCleaner.Tests.Addons.TileEditor;

/// <summary>
/// The compiled atlas, mapping and transition map do not depend on the order the file system lists the tilesets in:
/// the compiler places the packed tiles and every composite in the order it loads the tilesets, so it sorts them first.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class TmxAtlasCompileOrderTest
{
    [TestCase]
    public void TheSameTilesetsListedInTwoOrdersCompileToIdenticalFiles()
    {
        using var scratch = new TmxAtlasScratch();
        var tilesets = new[]
        {
            scratch.AddTileset("amber", new Color(1f, 0.75f, 0f), 0, 3),
            scratch.AddTileset("bronze", new Color(0.8f, 0.5f, 0.2f), 0, 1),
            scratch.AddTileset("cobalt", new Color(0f, 0.3f, 0.8f), 2, 3),
        };
        var map = scratch.AddMap((tilesets[0], 1), (tilesets[1], 5), (tilesets[2], 9));

        var inOrder = TmxAtlasScratch.HashesOfOutput(scratch.Compile(tilesets, [map]));
        var reversed = TmxAtlasScratch.HashesOfOutput(scratch.Compile(tilesets.Reverse().ToArray(), [map]));
        var rotated = TmxAtlasScratch.HashesOfOutput(scratch.Compile([tilesets[1], tilesets[2], tilesets[0]], [map]));

        foreach (var (file, hash) in inOrder)
        {
            AssertString(reversed[file])
                .OverrideFailureMessage($"{file} differs when the tilesets are listed in reverse")
                .IsEqual(hash);
            AssertString(rotated[file])
                .OverrideFailureMessage($"{file} differs when the tilesets are listed rotated")
                .IsEqual(hash);
        }
    }
}
#endif
